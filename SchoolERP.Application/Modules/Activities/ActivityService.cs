using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Activities;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Activities;

/// <inheritdoc cref="IActivityService"/>
public sealed class ActivityService(IActivityRepository activities, IFeeBilling billing, ICurrentUser user, IUnitOfWork unitOfWork) : IActivityService
{
    private static readonly string[] Kinds = ["event", "celebration", "competition", "sport", "field_trip", "club"];
    private static readonly string[] Statuses = ["planned", "open", "completed", "cancelled"];

    private static readonly Dictionary<string, string> KindLabel = new()
    {
        ["event"] = "Event", ["celebration"] = "Celebration", ["competition"] = "Competition", ["sport"] = "Sport",
        ["field_trip"] = "Field trip", ["club"] = "Club",
    };

    /// <summary>Registration is open only while an activity is planned or open.</summary>
    private static readonly string[] Accepting = ["planned", "open"];

    /// <summary>Allowed status moves; a completed activity is final.</summary>
    private static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["planned"] = ["open", "cancelled"], ["open"] = ["planned", "completed", "cancelled"], ["completed"] = [], ["cancelled"] = ["planned"],
    };

    private static string? Label(string kind) => KindLabel.GetValueOrDefault(kind);
    private static string? ClassName(SchoolClass? c) => c is null ? null : $"{c.Name}-{c.Section}";

    private static ActivityResponseDto Shape(Activity a, IReadOnlyCollection<ActivityParticipant> participants) => new(
        a.Id, a.Kind, Label(a.Kind), a.Title, a.Description, a.Venue, a.StartDate, a.EndDate, a.ClassId, ClassName(a.SchoolClass), a.Capacity, a.Fee,
        a.RequiresConsent, a.Status, a.Organizer, [.. Transitions.GetValueOrDefault(a.Status) ?? []],
        participants.Count, participants.Count(p => p.Status == "attended"), participants.Count(p => p.Consent == "pending"));

    private static DateOnly? Day(string? value) =>
        string.IsNullOrEmpty(value) ? null : Body.AsDate(value) ?? throw HttpException.BadRequest("Invalid value in the request");

    private static string? Blank(string? v) => v == "" ? null : v;

    public async Task<List<ActivityResponseDto>> ListAsync(string? kind, string? status, int? classId, string? from, string? to, CancellationToken ct = default) =>
        (await activities.ListAsync(Blank(kind), Blank(status), classId is 0 ? null : classId, Day(from), Day(to), ct))
        .Select(a => Shape(a, [.. a.ActivityParticipants])).ToList();

    private static void Validate(ActivityRequestDto r, bool partial)
    {
        if ((!partial || r.Kind is not null) && !Kinds.Contains(r.Kind)) throw HttpException.BadRequest($"Kind must be one of {string.Join(", ", Kinds)}");
        if ((!partial || r.Title is not null) && string.IsNullOrWhiteSpace(r.Title)) throw HttpException.BadRequest("Title is required");
        if (!partial && r.StartDate is null) throw HttpException.BadRequest("Start date is required");
        if (r.Fee is < 0) throw HttpException.BadRequest("Fee cannot be negative");
    }

    /// <summary>Copies the fields that were sent ('' clears text).</summary>
    private static void Apply(Activity a, ActivityRequestDto r)
    {
        if (r.Kind is not null) a.Kind = r.Kind;
        if (r.Title is not null) a.Title = r.Title.Trim();
        if (r.Description is not null) a.Description = Blank(r.Description);
        if (r.Venue is not null) a.Venue = Blank(r.Venue);
        if (r.StartDate is { } start) a.StartDate = start;
        if (r.EndDate is { } end) a.EndDate = end;
        if (r.ClassId is not null) a.ClassId = r.ClassId is 0 ? null : r.ClassId;
        if (r.Capacity is not null) a.Capacity = r.Capacity;
        if (r.Fee is { } fee) a.Fee = fee;
        if (r.RequiresConsent is { } consent) a.RequiresConsent = consent;
        if (r.Organizer is not null) a.Organizer = Blank(r.Organizer);
    }

    public async Task<int> CreateAsync(ActivityRequestDto request, CancellationToken ct = default)
    {
        Validate(request, partial: false);
        var start = request.StartDate!.Value;
        var end = request.EndDate ?? start;
        if (end < start) throw HttpException.BadRequest("The end date cannot be before the start date");
        if (request.ClassId is { } classId and not 0 && !await activities.ClassExistsAsync(classId, ct)) throw HttpException.NotFound("Class not found");

        var a = new Activity { CreatedBy = user.Id, EndDate = end };
        Apply(a, request);
        a.EndDate = end;
        // Field trips need parental consent by default; the form can still switch it off.
        if (request.RequiresConsent is null && request.Kind == "field_trip") a.RequiresConsent = true;
        activities.Add(a);
        await unitOfWork.SaveChangesAsync(ct);
        return a.Id;
    }

    public async Task UpdateAsync(int id, ActivityRequestDto request, CancellationToken ct = default)
    {
        var a = await activities.FindAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
        if (a.Status == "completed") throw HttpException.Conflict("A completed activity cannot be edited");
        Validate(request, partial: true);
        if ((request.EndDate ?? a.EndDate) < (request.StartDate ?? a.StartDate)) throw HttpException.BadRequest("The end date cannot be before the start date");

        if (request.Capacity is { } capacity)
        {
            var taken = await activities.ParticipantCountAsync(id, ct);
            if (capacity < taken) throw HttpException.Conflict($"{taken} students are already registered, so capacity cannot go below that");
        }
        // Switching consent on after students are registered would leave them without a consent state.
        if (request.RequiresConsent is { } consent && consent != a.RequiresConsent && await activities.ParticipantCountAsync(id, ct) > 0)
            throw HttpException.Conflict("Consent cannot be switched after students are registered");
        Apply(a, request);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetStatusAsync(int id, string? status, CancellationToken ct = default)
    {
        if (!Statuses.Contains(status)) throw HttpException.BadRequest("Status is invalid");
        var a = await activities.FindAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
        if (!Transitions[a.Status].Contains(status)) throw HttpException.Conflict($"Cannot move from {a.Status} to {status}");
        a.Status = status!;
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>An activity with attendance recorded is part of the school's history and is kept.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var a = await activities.FindAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
        if (await activities.RecordedCountAsync(id, ct) > 0)
            throw HttpException.Conflict("Attendance has been recorded for this activity, so it cannot be deleted. Cancel it instead.");
        activities.Remove(a);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- participants

    public async Task<ActivityParticipantsDto> ParticipantsAsync(int id, CancellationToken ct = default)
    {
        var a = await activities.GetWithClassAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
        var rows = await activities.ParticipantsWithStudentAsync(id, ct);
        return new ActivityParticipantsDto(Shape(a, rows), rows.Select(p => new ActivityParticipantDto(
            p.StudentId, $"{p.Student!.FirstName} {p.Student.LastName}", p.Student.AdmissionNo, ClassName(p.Student.SchoolClass),
            p.Status, p.Consent, p.Result, p.Remarks)).ToList());
    }

    /// <summary>
    /// Registers students, given directly or as a whole class. Students already registered are skipped, only active students are
    /// accepted, a class-only activity takes only its own class, and capacity is a hard limit.
    /// </summary>
    public Task<ActivityRegisterResultDto> RegisterAsync(int id, ActivityRegisterRequestDto request, CancellationToken ct = default) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var a = await activities.LockAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
            if (!Accepting.Contains(a.Status)) throw HttpException.Conflict($"Registration is closed for a {a.Status} activity");

            var ids = request.StudentIds is { Count: > 0 } list ? list.Distinct().ToList() : null;
            if (ids is null && request.ClassId is null or 0) throw HttpException.BadRequest("Choose students or a class");
            var students = await activities.ActiveStudentsAsync(ids, request.ClassId, ct);
            if (ids is not null && students.Count != ids.Count) throw HttpException.BadRequest("Every student must exist and be active");
            if (a.ClassId is { } own && students.Any(s => s.ClassId != own)) throw HttpException.BadRequest("This activity is only for its own class");

            var existing = (await activities.ParticipantIdsAsync(id, ct)).ToHashSet();
            var fresh = students.Where(s => !existing.Contains(s.Id)).ToList();
            if (a.Capacity is { } capacity and > 0 && existing.Count + fresh.Count > capacity)
                throw HttpException.Conflict($"Only {Math.Max(capacity - existing.Count, 0)} place(s) left (capacity {capacity})");

            activities.AddParticipants(fresh.Select(s => new ActivityParticipant
            {
                ActivityId = id, StudentId = s.Id, Status = "registered", Consent = a.RequiresConsent ? "pending" : "not_required",
            }));
            await unitOfWork.SaveChangesAsync(ct);
            return new ActivityRegisterResultDto(fresh.Count, students.Count - fresh.Count);
        }, ct);

    public async Task WithdrawAsync(int id, int studentId, CancellationToken ct = default)
    {
        var p = await activities.FindParticipantAsync(id, studentId, ct) ?? throw HttpException.NotFound("That student is not registered");
        if (p.Status != "registered") throw HttpException.Conflict("Attendance is already recorded for this student");
        activities.RemoveParticipant(p);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Marks who turned up. A trip that needs consent cannot take a child whose parent has not agreed.</summary>
    public async Task<int> MarkAttendanceAsync(int id, IReadOnlyList<ActivityAttendanceRecordDto?>? records, CancellationToken ct = default)
    {
        if (records is not { Count: > 0 }) throw HttpException.BadRequest("records must be a non-empty list");
        if (records.Any(r => r?.Status is not ("attended" or "absent" or "registered")))
            throw HttpException.BadRequest("Status must be attended, absent or registered");

        await unitOfWork.InTransactionAsync(async () =>
        {
            var a = await activities.FindAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
            if (a.Status is not ("open" or "completed")) throw HttpException.Conflict("Attendance can be recorded once the activity is open");
            var rows = (await activities.ParticipantsAsync(id, records.Select(r => r!.StudentId ?? 0).ToList(), ct)).ToDictionary(p => p.StudentId);
            foreach (var r in records)
            {
                if (!rows.TryGetValue(r!.StudentId ?? 0, out var p)) throw HttpException.BadRequest("Every student must be registered for this activity");
                if (r.Status == "attended" && a.RequiresConsent && p.Consent != "given")
                    throw HttpException.Conflict($"{p.StudentId}: consent has not been given, so this child cannot be marked as attended");
                p.Status = r.Status!;
                await unitOfWork.SaveChangesAsync(ct);
            }
            return true;
        }, ct);
        return records.Count;
    }

    /// <summary>A result (such as "1st place") only makes sense for someone who actually took part.</summary>
    public async Task SetResultAsync(int id, int studentId, ActivityResultRequestDto request, CancellationToken ct = default)
    {
        var p = await activities.FindParticipantAsync(id, studentId, ct) ?? throw HttpException.NotFound("That student is not registered");
        if (p.Status != "attended") throw HttpException.Conflict("Mark the student as attended before recording a result");
        if ((request.Result ?? "").Length > 80) throw HttpException.BadRequest("Result must be 80 characters or fewer");
        p.Result = request.Result?.Trim() is { Length: > 0 } result ? result : null;
        p.Remarks = request.Remarks?.Trim() is { Length: > 0 } remarks ? remarks : null;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetConsentAsync(int id, int studentId, string? consent, CancellationToken ct = default)
    {
        if (consent is not ("given" or "declined" or "pending")) throw HttpException.BadRequest("Consent must be given, declined or pending");
        var p = await activities.FindParticipantAsync(id, studentId, ct);
        if (p?.Activity is null) throw HttpException.NotFound("That student is not registered");
        if (!p.Activity.RequiresConsent) throw HttpException.Conflict("This activity does not need consent");
        if (p.Status == "attended" && consent != "given") throw HttpException.Conflict("This student has already attended");
        if (p.Activity.Status is "completed" or "cancelled") throw HttpException.Conflict($"The activity is {p.Activity.Status}");
        p.Consent = consent;
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Bills the activity fee to every participant who is going (consent given or not needed, not absent) as an ordinary fee.
    /// Safe to repeat: a student already billed is skipped.
    /// </summary>
    public async Task<ActivityBillResultDto> BillAsync(int id, CancellationToken ct = default)
    {
        var a = await activities.GetAsync(id, ct) ?? throw HttpException.NotFound("Activity not found");
        if (Math.Round(a.Fee * 100) <= 0) throw HttpException.BadRequest("This activity has no fee");
        if (a.Status == "cancelled") throw HttpException.Conflict("The activity is cancelled");
        var going = await activities.GoingStudentIdsAsync(id, ct);
        var title = $"Activity: {a.Title}";
        if (title.Length > 120) title = title[..120];
        var (created, skipped) = await unitOfWork.InTransactionAsync(() => billing.BillStudentsAsync(going, title, a.Fee, a.StartDate, ct), ct);
        return new ActivityBillResultDto(created, skipped);
    }

    // ---------------------------------------------------------------- views

    public async Task<List<StudentActivityDto>> ForStudentAsync(int studentId, CancellationToken ct = default) =>
        (await activities.ForStudentAsync(studentId, ct)).Select(p => new StudentActivityDto(
            p.ActivityId, p.Activity!.Title, p.Activity.Kind, Label(p.Activity.Kind), p.Activity.StartDate, p.Activity.EndDate, p.Activity.Venue,
            p.Activity.Fee, p.Activity.Status, p.Activity.RequiresConsent, p.Status, p.Consent, p.Result)).ToList();

    /// <summary>Participation for a date range: per-kind totals, per-activity turnout, the most active students and achievements.</summary>
    public async Task<ActivitySummaryDto> SummaryAsync(string? from, string? to, CancellationToken ct = default)
    {
        var rows = await activities.SummaryAsync(Day(from), Day(to), ct);
        var byKind = new Dictionary<string, ActivityKindTotalDto>();
        var students = new Dictionary<int, ActiveStudentDto>();
        var achievements = new List<ActivityAchievementDto>();
        var perActivity = new List<ActivityTurnoutDto>();
        foreach (var a in rows)
        {
            var participants = a.ActivityParticipants.OrderBy(p => p.Id).ToList();
            var attended = participants.Count(p => p.Status == "attended");
            var k = byKind.GetValueOrDefault(a.Kind) ?? new ActivityKindTotalDto(a.Kind, Label(a.Kind), 0, 0, 0);
            byKind[a.Kind] = k with { Activities = k.Activities + 1, Participants = k.Participants + participants.Count, Attended = k.Attended + attended };
            foreach (var p in participants)
            {
                var name = $"{p.Student!.FirstName} {p.Student.LastName}";
                if (p.Status == "attended")
                {
                    var s = students.GetValueOrDefault(p.StudentId) ?? new ActiveStudentDto(p.StudentId, name, p.Student.AdmissionNo, 0);
                    students[p.StudentId] = s with { Count = s.Count + 1 };
                }
                if (!string.IsNullOrEmpty(p.Result))
                    achievements.Add(new ActivityAchievementDto(name, p.Student.AdmissionNo, a.Title, Label(a.Kind), a.StartDate, p.Result));
            }
            perActivity.Add(new ActivityTurnoutDto(
                a.Id, a.Title, Label(a.Kind), a.StartDate, a.Status, participants.Count, attended,
                participants.Count > 0 ? Math.Floor((double)attended / participants.Count * 1000 + 0.5) / 10 : null));
        }
        return new ActivitySummaryDto(
            [.. byKind.Values], perActivity, [.. students.Values.OrderByDescending(s => s.Count).Take(10)], achievements);
    }
}
