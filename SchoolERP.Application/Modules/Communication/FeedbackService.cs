using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Communication;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Communication;

/// <inheritdoc cref="IFeedbackService"/>
public sealed class FeedbackService(
    IFeedbackRepository feedback, IUserRepository users, ISettingsReader settings, IPushService push, ICurrentUser user, IUnitOfWork unitOfWork)
    : IFeedbackService
{
    private static readonly string[] Kinds = ["feedback", "grievance"];
    private static readonly string[] Statuses = ["open", "in_progress", "resolved", "closed"];
    private static readonly string[] Priorities = ["low", "normal", "high"];
    private static readonly string[] CategoryList = ["Academics", "Teachers & staff", "Fees", "Transport", "Facilities", "Safety", "Food & hostel", "Other"];

    private static readonly FeedbackLevelDto[] Levels =
    [
        new(1, "Class teacher / department head", "L1"), new(2, "School office", "L2"), new(3, "Principal", "L3"),
    ];

    private static string LevelLabel(int n) => Levels.FirstOrDefault(l => l.Level == n)?.Label ?? "";
    private static bool Settled(string status) => status is "resolved" or "closed";
    private static string PortalUrl(Feedback f) => f.SubmittedByRole == "staff" ? "/feedback" : "/portal?tab=Feedback";

    public IReadOnlyList<string> Categories => CategoryList;

    public async Task<FeedbackMetaDto> MetaAsync(CancellationToken ct = default) =>
        new([.. Levels], await settings.GetNumberAsync("grievance.escalateAfterDays", ct));

    /// <summary>The staff member who handles level 1: a student's class teacher, or the head of a staff sender's department.</summary>
    private async Task<int?> LevelOneHandlerAsync(Feedback f, CancellationToken ct)
    {
        if (f.StudentId is { } studentId) return await feedback.ClassTeacherOfStudentAsync(studentId, ct);
        if (f.SubmittedByRole != "staff") return null;
        if (await feedback.StaffIdOfUserAsync(f.SubmittedByUserId, ct) is not { } staffId) return null;
        var head = await feedback.DepartmentHeadOfStaffAsync(staffId, ct);
        return head is { } h && h != staffId ? h : null;
    }

    /// <summary>Whether the signed-in user may act on the item at its current level; an admin can act at any level.</summary>
    private async Task<bool> CanActAsync(Feedback f, CancellationToken ct)
    {
        if (user.Role == "admin") return true;
        if (f.Kind != "grievance" || f.Level != 1 || user.StaffId is not { } staffId) return false;
        return await LevelOneHandlerAsync(f, ct) == staffId && f.SubmittedByUserId != user.Id;
    }

    /// <summary>What a reader sees: an anonymous sender, and the child, are hidden from everyone but the sender.</summary>
    private async Task<FeedbackResponseDto> ShapeAsync(Feedback f, bool asHandler, bool own, CancellationToken ct)
    {
        var hide = f.Anonymous && !own;
        var acting = asHandler && await CanActAsync(f, ct);
        return new FeedbackResponseDto(
            f.Id, f.TicketNo, f.Kind, f.Category, f.Subject, f.Details, f.Rating, f.Anonymous,
            hide ? "Anonymous" : f.SubmittedByName, hide ? null : f.SubmittedByRole,
            hide || f.Student is null ? null : $"{f.Student.FirstName} {f.Student.LastName}",
            hide || f.Student?.SchoolClass is not { } c ? null : $"{c.Name}-{c.Section}",
            f.Status, f.Priority, f.Level, LevelLabel(f.Level), acting && !Settled(f.Status),
            acting && f.Kind == "grievance" && f.Level < 3 && !Settled(f.Status),
            f.Response, f.RespondedByName, f.RespondedOn, f.Addondt,
            f.FeedbackLogs.OrderBy(l => l.Id).Select(l => new FeedbackTimelineDto(l.Action, l.Level, LevelLabel(l.Level), l.Note, l.ByName, l.Addondt)).ToList());
    }

    private void Log(int feedbackId, string action, int level, string? note, string? byName) =>
        feedback.AddLog(new FeedbackLog
        {
            FeedbackId = feedbackId, Action = action, Level = level, Note = string.IsNullOrEmpty(note) ? null : note.Length > 500 ? note[..500] : note,
            ByName = byName,
        });

    /// <summary>Tells whoever handles this level that something is waiting: the level-1 person, or the admins.</summary>
    private async Task NotifyLevelAsync(Feedback f, string title, CancellationToken ct)
    {
        var ids = new List<int?>();
        if (f.Level == 1 && await LevelOneHandlerAsync(f, ct) is { } staffId && await feedback.UserIdOfStaffAsync(staffId, ct) is { } handler)
            ids.Add(handler);
        if (ids.Count == 0) ids = [.. (await users.IdsWithRolesAsync(["admin"], ct)).Select(i => (int?)i)];
        await push.NotifyUsersAsync(ids, title, $"{f.TicketNo}: {f.Subject}", "/feedback", ct);
    }

    public async Task<FeedbackSubmittedDto> SubmitAsync(FeedbackRequestDto request, int? studentId, string senderRole, CancellationToken ct = default)
    {
        if (!Kinds.Contains(request.Kind)) throw HttpException.BadRequest("Choose feedback or grievance");
        if (!CategoryList.Contains(request.Category)) throw HttpException.BadRequest("Choose a category");
        var subject = (request.Subject ?? "").Trim();
        if (subject == "") throw HttpException.BadRequest("A subject is required");
        if (subject.Length > 150) throw HttpException.BadRequest("The subject can be at most 150 characters");
        if (string.IsNullOrWhiteSpace(request.Details)) throw HttpException.BadRequest("Please describe it");
        if (request.Details.Length > 3000) throw HttpException.BadRequest("The description can be at most 3000 characters");
        if (request.Rating is { } r && (r != Math.Floor(r) || r < 1 || r > 5)) throw HttpException.BadRequest("Rating must be from 1 to 5");

        var row = new Feedback
        {
            TicketNo = await Numbering.NextAsync(
                await settings.GetStringAsync("numbering.grievance", ct),
                async () => await feedback.MaxIdAsync(ct),
                async candidate => await feedback.TicketExistsAsync(candidate, ct)),
            Kind = request.Kind!, Category = request.Category!, Subject = subject, Details = request.Details.Trim(),
            Rating = request.Kind == "feedback" && request.Rating is { } stars ? (int)stars : null,
            Anonymous = request.Anonymous == true,
            SubmittedByUserId = user.Id, SubmittedByName = user.Name ?? "", SubmittedByRole = senderRole,
            StudentId = studentId is 0 ? null : studentId,
            Status = "open", Priority = request.Kind == "grievance" ? "high" : "normal", Level = 2, LastActionOn = DateTime.UtcNow,
        };
        // a grievance starts at level 1 when there is someone there to handle it; otherwise it goes to the office
        if (row.Kind == "grievance" && await LevelOneHandlerAsync(row, ct) is not null) row.Level = 1;
        feedback.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        Log(row.Id, "submitted", row.Level, null, row.Anonymous ? null : user.Name);
        await unitOfWork.SaveChangesAsync(ct);
        await NotifyLevelAsync(row, row.Kind == "grievance" ? "New grievance" : "New feedback", ct);
        return new FeedbackSubmittedDto(row.Id, row.TicketNo, row.Level, LevelLabel(row.Level));
    }

    /// <summary>Moves an untouched grievance up a level once it has waited too long. Runs whenever the lists are read.</summary>
    private async Task AutoEscalateAsync(CancellationToken ct)
    {
        var days = (int)await settings.GetNumberAsync("grievance.escalateAfterDays", ct);
        if (days <= 0) return;
        foreach (var f in await feedback.StaleGrievancesAsync(DateTime.UtcNow.AddDays(-days), ct))
        {
            f.Level += 1;
            f.LastActionOn = DateTime.UtcNow;
            Log(f.Id, "auto_escalated", f.Level, $"No reply for {days} day{(days == 1 ? "" : "s")}", null);
            await unitOfWork.SaveChangesAsync(ct);
            await NotifyLevelAsync(f, "Grievance escalated to you", ct);
            await push.NotifyUsersAsync([f.SubmittedByUserId], $"{f.TicketNo}: escalated", $"Moved up to {LevelLabel(f.Level)}.", PortalUrl(f), ct);
        }
    }

    public async Task<List<FeedbackResponseDto>> ListAsync(string? kind, string? status, CancellationToken ct = default)
    {
        await AutoEscalateAsync(ct);
        var admin = user.Role == "admin";
        var rows = await feedback.ListAsync(admin, user.Id, string.IsNullOrEmpty(kind) ? null : kind, string.IsNullOrEmpty(status) ? null : status, ct);
        var result = new List<FeedbackResponseDto>();
        foreach (var f in rows)
        {
            var mine = f.SubmittedByUserId == user.Id;
            if (!admin && !mine && !await CanActAsync(f, ct)) continue; // a level-1 grievance of somebody else's class stays hidden
            result.Add(await ShapeAsync(f, asHandler: true, own: mine, ct));
        }
        return result;
    }

    public async Task<List<FeedbackResponseDto>> OwnAsync(int? studentId, CancellationToken ct = default)
    {
        await AutoEscalateAsync(ct);
        var result = new List<FeedbackResponseDto>();
        foreach (var f in await feedback.OwnAsync(user.Id, studentId, ct)) result.Add(await ShapeAsync(f, asHandler: false, own: true, ct));
        return result;
    }

    private async Task<Feedback> LoadAsync(int id, CancellationToken ct)
    {
        var row = await feedback.WithDetailAsync(id, ct) ?? throw HttpException.NotFound("Not found");
        if (!await CanActAsync(row, ct)) throw HttpException.Forbidden("This item is not with you at the moment");
        return row;
    }

    public async Task RespondAsync(int id, FeedbackRespondRequestDto request, CancellationToken ct = default)
    {
        var row = await LoadAsync(id, ct);
        var status = string.IsNullOrEmpty(request.Status) ? null : request.Status;
        var priority = string.IsNullOrEmpty(request.Priority) ? null : request.Priority;
        if (status is not null && !Statuses.Contains(status)) throw HttpException.BadRequest("Status is invalid");
        if (priority is not null && !Priorities.Contains(priority)) throw HttpException.BadRequest("Priority is invalid");
        var text = request.Response is null ? row.Response : request.Response.Trim() is { Length: > 0 } t ? t : null;
        if (Settled(status ?? row.Status) && text is null) throw HttpException.BadRequest("Write a response before resolving or closing");
        var replied = text != row.Response;
        var statusChanged = status is not null && status != row.Status;

        if (status is not null) row.Status = status;
        if (priority is not null && user.Role == "admin") row.Priority = priority;
        row.Response = text;
        row.LastActionOn = DateTime.UtcNow;
        if (replied)
        {
            row.RespondedByName = user.Name;
            row.RespondedOn = DateTime.UtcNow;
            Log(row.Id, "replied", row.Level, text, user.Name);
        }
        if (statusChanged) Log(row.Id, "status", row.Level, $"Marked {ReplaceFirst(status!, "_", " ")}", user.Name);
        await unitOfWork.SaveChangesAsync(ct);

        var word = row.Status switch { "resolved" => "resolved", "closed" => "closed", "in_progress" => "being looked into", _ => "update" };
        await push.NotifyUsersAsync([row.SubmittedByUserId], $"{row.TicketNo}: {word}", text is null ? row.Subject : text.Length > 140 ? text[..140] : text, PortalUrl(row), ct);
    }

    /// <summary>JS String.replace with a string pattern: only the first occurrence.</summary>
    private static string ReplaceFirst(string s, string find, string with)
    {
        var i = s.IndexOf(find, StringComparison.Ordinal);
        return i < 0 ? s : s[..i] + with + s[(i + find.Length)..];
    }

    public async Task EscalateAsync(int id, FeedbackEscalateRequestDto request, CancellationToken ct = default)
    {
        var row = await LoadAsync(id, ct);
        if (row.Kind != "grievance") throw HttpException.BadRequest("Only a grievance can be escalated");
        if (Settled(row.Status)) throw HttpException.Conflict("This grievance is already settled");
        if (row.Level >= 3) throw HttpException.Conflict("It is already with the principal, the highest level");
        if (string.IsNullOrWhiteSpace(request.Note)) throw HttpException.BadRequest("Say why it is being escalated");
        row.Level += 1;
        row.Status = "open";
        row.LastActionOn = DateTime.UtcNow;
        Log(row.Id, "escalated", row.Level, request.Note, user.Name);
        await unitOfWork.SaveChangesAsync(ct);
        await NotifyLevelAsync(row, "Grievance escalated to you", ct);
        await push.NotifyUsersAsync([row.SubmittedByUserId], $"{row.TicketNo}: escalated", $"Moved up to {LevelLabel(row.Level)}.", PortalUrl(row), ct);
    }
}
