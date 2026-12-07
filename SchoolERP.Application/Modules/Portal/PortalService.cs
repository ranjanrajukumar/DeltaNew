using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Activities;
using SchoolERP.Contracts.DTOs.Attendance;
using SchoolERP.Contracts.DTOs.Communication;
using SchoolERP.Contracts.DTOs.Documents;
using SchoolERP.Contracts.DTOs.Exams;
using SchoolERP.Contracts.DTOs.Portal;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Portal;

/// <inheritdoc cref="IPortalService"/>
public sealed partial class PortalService(
    ICurrentUser user, IPortalRepository portal, IStudentRepository students, IParentRepository parents, IStudentAccountRepository accounts,
    IRecordExtras extras, IExamsService exams, IExamExtrasService examExtras, IFeesService fees, IStudentLeaveService leaves,
    ILeaveTypesService leaveTypes, IHomeworkService homework, IStudyMaterialService materials, ICalendarService calendar,
    ITransportService transport, IActivityService activities, IFeedbackService feedback, IDocumentService documents) : IPortalService
{
    private static readonly string[] HostelDays = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"];
    private static readonly string[] HostelMeals = ["breakfast", "lunch", "snacks", "dinner"];

    /// <summary>The viewer's students: id → relation ("Self" for a student). Set by <see cref="AuthorizeAsync"/>.</summary>
    private Dictionary<int, string> _children = [];

    private bool IsStudent => user.Role == "student";
    private string[] NoticeAudiences => IsStudent ? ["all", "students"] : ["all", "parents"];
    private string[] CalendarAudiences => IsStudent ? ["all"] : ["all", "parents"];

    private static string? ClassName(SchoolClass? c) => c is null ? null : $"{c.Name}-{c.Section}";

    private static string FullName(Student s) =>
        string.Join(' ', new[] { s.FirstName, s.MiddleName, s.LastName }.Where(p => !string.IsNullOrEmpty(p)));

    private static DateOnly DaysFromNow(int days) => Clock.Today().AddDays(days);

    /// <summary>Math.round: halves go up.</summary>
    private static double JsRound(double v) => Math.Floor(v + 0.5);

    // ---------------------------------------------------------------- who may see what

    public async Task AuthorizeAsync(string method, string path, CancellationToken ct = default)
    {
        if (IsStudent)
        {
            if (method != "GET" && !StudentWrites().IsMatch(path))
                throw HttpException.Forbidden("Students have a read-only portal. Please ask your parent or the school office.");
            var account = await accounts.ForUserWithStudentAsync(user.Id, ct) ?? throw HttpException.NotFound("No student profile for this account");
            if (account.Student!.Status != "active") throw HttpException.Forbidden("This account is no longer active");
            _children = new() { [account.StudentId] = "Self" };
            return;
        }
        var parent = await parents.ForUserAsync(user.Id, ct) ?? throw HttpException.NotFound("No parent profile for this account");
        _children = (await parents.LinksAsync(parent.Id, ct)).GroupBy(l => l.StudentId).ToDictionary(g => g.Key, g => g.Last().Relation);
    }

    /// <summary>A child that is not linked to this viewer looks exactly like one that does not exist.</summary>
    private async Task<Student> OwnChildAsync(int studentId, CancellationToken ct)
    {
        if (!_children.ContainsKey(studentId)) throw HttpException.NotFound("Student not found");
        return await students.GetWithClassAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
    }

    public Task<Student> ChildAsync(int studentId, CancellationToken ct = default) => OwnChildAsync(studentId, ct);

    private async Task<ClassTeacherDto?> ClassTeacherOfAsync(Student s, CancellationToken ct)
    {
        if (s.SchoolClass?.ClassTeacherId is not { } id) return null;
        var t = await portal.StaffAsync(id, ct);
        static string? Opt(string? v) => string.IsNullOrEmpty(v) ? null : v;
        return t is null ? null : new ClassTeacherDto($"{t.FirstName} {t.LastName}", Opt(t.Designation), Opt(t.Phone), Opt(t.Email));
    }

    // ---------------------------------------------------------------- the child

    public async Task<List<PortalChildDto>> ChildrenAsync(CancellationToken ct = default)
    {
        var rows = await portal.StudentsWithClassAsync(_children.Keys.ToList(), ct);
        var withPhoto = await students.WithPhotoAsync(rows.Select(s => s.Id).ToList(), ct);
        return rows.Select(s => new PortalChildDto(s.Id, FullName(s), s.AdmissionNo, ClassName(s.SchoolClass), _children[s.Id], withPhoto.Contains(s.Id))).ToList();
    }

    public async Task<Photo> PhotoAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await portal.StudentPhotoAsync(s.Id, ct) ?? throw HttpException.NotFound("No photo");
    }

    /// <summary>JS truthiness of a JSON value.</summary>
    private static bool Truthy(JsonNode? v) => v switch
    {
        null => false,
        JsonValue j when j.TryGetValue<bool>(out var b) => b,
        JsonValue j when j.TryGetValue<string>(out var s) => s != "",
        JsonValue j => Body.AsNumber(j) is { } n && n != 0 && !double.IsNaN(n),
        _ => true,
    };

    public async Task<PortalProfileDto> ProfileAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var x = await extras.LoadAsync("student", s.Id, ct);
        var cls = s.SchoolClass;
        s.SchoolClass = null;
        var columns = JsonDefaults.ToJsonObject(s);
        s.SchoolClass = cls;

        JsonNode? Value(string field)
        {
            if (field == "$class") return ClassName(cls);
            if (field == "$currentAddress") return Truthy(x["sameAsPermanent"]) ? "Same as the permanent address" : x["curAddress"]?.DeepClone();
            var v = columns[field] ?? x[field];
            if (v is JsonValue j)
            {
                if (j.TryGetValue<bool>(out var b)) return b ? "Yes" : null;
                if (j.TryGetValue<string>(out var str) && IsoTimestamp().IsMatch(str)) return str[..10];
            }
            return v?.DeepClone();
        }

        static bool Filled(JsonNode? v) => v is not null && !(v is JsonValue j && j.TryGetValue<string>(out var str) && str == "");

        var sections = PortalProfile.Sections
            .Select(sec => new PortalProfileSectionDto(sec.Title, sec.Rows
                .Select(r => (r.Label, Value: Value(r.Field))).Where(r => Filled(r.Value))
                .Select(r => new object?[] { r.Label, r.Value }).ToList()))
            .Where(sec => sec.Rows.Count > 0).ToList();
        return new PortalProfileDto(
            FullName(s),
            (await students.WithPhotoAsync([s.Id], ct)).Contains(s.Id),
            await ClassTeacherOfAsync(s, ct),
            sections,
            x["qualifications"] is JsonArray q ? q.DeepClone() : new JsonArray(),
            x["siblings"] is JsonArray sib ? sib.DeepClone() : new JsonArray());
    }

    public async Task<PortalLibraryDto> LibraryAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var card = await portal.LibraryCardAsync(s.Id, ct);
        var today = Clock.Today();
        return new PortalLibraryDto(
            card is null ? null : new PortalLibraryCardDto(card.CardNo, card.MemberSince, card.ValidUntil, card.MaxBooks, card.Status),
            (await portal.LoansAsync(s.Id, 100, ct)).Select(i => new PortalLoanDto(
                i.Id, i.Book?.Title ?? "Book removed", i.Book?.Author, i.IssuedOn, i.DueOn, i.ReturnedOn, i.Fine, i.ReturnedOn is null && i.DueOn < today)).ToList());
    }

    public async Task<List<PortalOnlineClassDto>> OnlineClassesAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (s.ClassId is not { } classId) return [];
        var today = Clock.Today();
        return (await portal.OnlineClassesAsync(classId, DaysFromNow(-7), ct)).Select(c => new PortalOnlineClassDto(
            c.Id, c.Title, c.Subject?.Name, c.ClassDate, c.StartTime, c.EndTime, c.Link, c.TeacherName, c.Notes, c.ClassDate == today)).ToList();
    }

    public async Task<PortalTransportDto?> TransportAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var row = await portal.TransportAsync(s.Id, ct);
        return row is null ? null : new PortalTransportDto(
            row.TransportRoute?.Name, row.TransportStop?.Name, row.TransportStop?.PickupTime, row.TransportRoute?.MonthlyFee, row.TripType,
            row.StartDate, row.AuthorizedPickupName, row.AuthorizedPickupPhone);
    }

    public async Task<RouteBusDto?> BusLocationAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var row = await portal.TransportAsync(s.Id, ct);
        return row?.TransportRoute is { } route ? await transport.RouteBusAsync(route.Name, ct) : null;
    }

    // ---------------------------------------------------------------- hostel (read only)

    public async Task<object> HostelAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var a = await portal.AllocationAsync(s.Id, ct);
        if (a is null) return new { allocated = false };
        var room = a.HostelRoom!;
        var h = room.Hostel!;
        return new PortalHostelDto(
            true, h.Name, h.Type, h.WardenName, h.WardenPhone, h.Address, room.RoomNo, a.BedNo, a.MealPlan, a.StartDate, room.MonthlyFee,
            a.SecurityDeposit, a.LocalGuardianName, a.LocalGuardianPhone, a.LocalGuardianRelation, a.ConsentReceived);
    }

    public async Task<List<PortalMealDto>> HostelMealsAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var a = await portal.AllocationAsync(s.Id, ct);
        if (a is null) return [];
        return (await portal.MealsAsync(a.HostelRoom!.HostelId, ct))
            .OrderBy(m => Array.IndexOf(HostelDays, m.Day)).ThenBy(m => Array.IndexOf(HostelMeals, m.Meal))
            .Select(m => new PortalMealDto(m.Id, m.Day, m.Meal, m.Items)).ToList();
    }

    private static DateOnly DayOr(string? value, DateOnly fallback) =>
        string.IsNullOrEmpty(value) ? fallback : Body.AsDate(value) ?? throw HttpException.BadRequest("Invalid value in the request");

    public async Task<List<PortalAttendanceDayDto>> HostelAttendanceAsync(int studentId, string? from, string? to, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return (await portal.HostelMarksAsync(s.Id, DayOr(from, DaysFromNow(-30)), DayOr(to, Clock.Today()), ct))
            .Select(r => new PortalAttendanceDayDto(r.Date, r.Status)).ToList();
    }

    public async Task<List<PortalVisitorDto>> HostelVisitorsAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return (await portal.VisitorsAsync(s.Id, 20, ct))
            .Select(v => new PortalVisitorDto(v.Id, v.VisitorName, v.Relation, v.Purpose, v.CheckIn, v.CheckOut)).ToList();
    }

    // ---------------------------------------------------------------- messages, notices, overview

    public async Task<List<PortalMessageDto>> MessagesAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return (await portal.MessagesAsync(s.Id, 50, ct)).Select(m => new PortalMessageDto(m.Id, m.Kind, m.Channel, m.Subject, m.Body, m.CreatedAt)).ToList();
    }

    public async Task<List<JsonObject>> NoticesAsync(CancellationToken ct = default) =>
        (await portal.NoticesAsync(NoticeAudiences, 50, ct)).Select(n => JsonDefaults.ToJsonObject(n)).ToList();

    private static long Cents(JsonNode? amount) => (long)JsRound((Body.AsNumber(amount) ?? 0) * 100);

    public async Task<PortalOverviewDto> OverviewAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var classTeacher = await ClassTeacherOfAsync(s, ct);
        var marks = await portal.AttendanceSinceAsync(s.Id, DaysFromNow(-30), ct);
        var feeRows = await fees.ListAsync(s.Id, null, null, ct);
        int Count(string status) => marks.Count(m => m.Status == status);
        var attended = marks.Count - Count("absent");
        return new PortalOverviewDto(
            classTeacher,
            new PortalAttendanceSummaryDto(
                marks.Count, Count("present"), Count("late"), Count("absent"),
                marks.Count > 0 ? JsRound((double)attended / marks.Count * 1000) / 10 : null),
            new PortalFeeSummaryDto(feeRows.Sum(f => Cents(f["balance"])) / 100m, feeRows.Count(f => (string?)f["status"] == "overdue")));
    }

    public async Task<object> FeesAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return new { fees = await fees.ListAsync(s.Id, null, null, ct), payments = await fees.PaymentHistoryAsync(s.Id, ct) };
    }

    public async Task<List<PortalAttendanceDayDto>> AttendanceAsync(int studentId, string? from, string? to, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var today = Clock.Today();
        return (await portal.AttendanceBetweenAsync(s.Id, DayOr(from, new DateOnly(today.Year, today.Month, 1)), DayOr(to, today), ct))
            .Select(a => new PortalAttendanceDayDto(a.Date, a.Status)).ToList();
    }

    // ---------------------------------------------------------------- results and revaluation

    /// <summary>Every exam of the child's class with the child's own result row; the row's name is the exam's.</summary>
    public async Task<List<JsonObject>> ResultsAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (s.ClassId is not { } classId) return [];
        var rows = new List<JsonObject>();
        foreach (var exam in await portal.ExamsAsync(classId, ct))
        {
            var summary = (await exams.ResultsAsync(exam.Id, ct: ct)).Rows.FirstOrDefault(r => r.StudentId == s.Id);
            if (summary is null) continue;
            var json = summary.ToJson();
            json["examId"] = exam.Id;
            json["name"] = exam.Name;
            rows.Add(json);
        }
        return rows;
    }

    public async Task<JsonObject> ReportCardAsync(int studentId, int examId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await exams.ReportCardAsync(examId, s.Id, ct);
    }

    public async Task<List<JsonObject>> RevaluationsAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await examExtras.ListRevaluationsAsync(null, s.Id, null, ct);
    }

    public async Task<int> RequestRevaluationAsync(int studentId, PortalRevaluationRequestDto request, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await examExtras.RequestRevaluationAsync(new RevaluationRequestDto(request.ExamId, s.Id, request.SubjectId, request.Reason), user.Id, ct);
    }

    // ---------------------------------------------------------------- leave

    public async Task<List<PortalLeaveTypeDto>> LeaveTypesAsync(CancellationToken ct = default) =>
        (await leaveTypes.ListAsync("student", false, ct)).Select(t => new PortalLeaveTypeDto(t.Id, t.Name, t.YearlyDays, t.AutoApproveDays)).ToList();

    public async Task<List<PortalLeaveBalanceDto>> LeaveBalanceAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        var year = DateTime.Now.Year;
        var rows = new List<PortalLeaveBalanceDto>();
        foreach (var t in await leaveTypes.ListAsync("student", false, ct))
            rows.Add(new PortalLeaveBalanceDto(t.Id, t.Name, t.YearlyDays, await leaveTypes.DaysUsedAsync("student", s.Id, t.Id, year, ct: ct)));
        return rows;
    }

    public async Task<List<JsonObject>> LeavesAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await leaves.ListAsync(null, s.Id, null, null, ct);
    }

    public async Task<int> ApplyLeaveAsync(int studentId, PortalLeaveRequestDto request, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await leaves.ApplyAsync(
            new StudentLeaveRequestDto(s.Id, request.LeaveTypeId, request.FromDate, request.ToDate, null, null, null, request.Reason),
            user.Id, user.Role ?? "parent", ct);
    }

    public async Task CancelLeaveAsync(int studentId, int leaveId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        await leaves.CancelAsync(leaveId, s.Id, ct);
    }

    // ---------------------------------------------------------------- coursework, calendar, timetable

    public async Task<List<JsonObject>> HomeworkAsync(int studentId, CancellationToken ct = default) =>
        await homework.ForStudentAsync(await OwnChildAsync(studentId, ct), ct);

    public async Task<List<JsonObject>> MaterialsAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return s.ClassId is { } classId ? await materials.ListAsync(classId, null, ct) : [];
    }

    /// <summary>The syllabus of the child's class, subject by subject, with how far each subject has been taught.</summary>
    public async Task<List<PortalSyllabusSubjectDto>> SyllabusAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (s.ClassId is not { } classId) return [];
        var topics = await portal.SyllabusAsync(classId, ct);
        var names = await portal.SubjectNamesAsync(ct);
        return topics.GroupBy(t => t.SubjectId).Select(g =>
        {
            var list = g.ToList();
            var done = list.Count(t => t.Status == "completed");
            return new PortalSyllabusSubjectDto(
                g.Key, names.GetValueOrDefault(g.Key) ?? "Subject", list.Count, done, (int)JsRound((double)done / list.Count * 100),
                list.Select(t => new PortalSyllabusTopicDto(t.Id, t.Sequence, t.Title, t.Objective, t.Status, t.PlannedDate, t.CompletedOn)).ToList());
        }).ToList();
    }

    /// <summary>Upcoming school calendar for families (default: today to 60 days on, at most about a year).</summary>
    public async Task<List<JsonObject>> CalendarAsync(string? from, string? to, CancellationToken ct = default)
    {
        static DateOnly? Day(string? v) =>
            v is not null && IsoDay().IsMatch(v) && DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        var start = Day(from) ?? Clock.Today();
        var end = Day(to) ?? DaysFromNow(60);
        if (end < start) throw HttpException.BadRequest("The end date cannot be before the start date");
        if (end.DayNumber - start.DayNumber > 400) throw HttpException.BadRequest("Ask for at most about a year at a time");
        return await calendar.EventsBetweenAsync(start, end, CalendarAudiences, ct);
    }

    public async Task<List<PortalTimetableSlotDto>> TimetableAsync(int studentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (s.ClassId is not { } classId) return [];
        return (await portal.TimetableAsync(classId, ct)).Select(t => new PortalTimetableSlotDto(
            t.Id, t.Day, t.Period, t.Subject!.Name, t.Staff is { } st ? $"{st.FirstName} {st.LastName}" : null)).ToList();
    }

    // ---------------------------------------------------------------- activities, feedback and certificates

    public async Task<List<StudentActivityDto>> ActivitiesAsync(int studentId, CancellationToken ct = default) =>
        await activities.ForStudentAsync((await OwnChildAsync(studentId, ct)).Id, ct);

    public async Task SetConsentAsync(int studentId, int activityId, string? consent, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (consent is not ("given" or "declined")) throw HttpException.BadRequest("Consent must be given or declined");
        await activities.SetConsentAsync(activityId, s.Id, consent, ct);
    }

    public async Task<List<FeedbackResponseDto>> FeedbackAsync(int studentId, CancellationToken ct = default) =>
        await feedback.OwnAsync((await OwnChildAsync(studentId, ct)).Id, ct);

    public async Task<FeedbackSubmittedDto> SubmitFeedbackAsync(int studentId, FeedbackRequestDto request, CancellationToken ct = default) =>
        await feedback.SubmitAsync(request, (await OwnChildAsync(studentId, ct)).Id, user.Role ?? "parent", ct);

    public async Task<List<DocumentResponseDto>> DocumentsAsync(int studentId, CancellationToken ct = default) =>
        await documents.ListAsync(null, null, (await OwnChildAsync(studentId, ct)).Id, ct);

    public async Task<int> RequestDocumentAsync(int studentId, PortalDocumentRequestDto request, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        if (IsStudent && request.Type == "transfer")
            throw HttpException.Forbidden("A transfer certificate is requested by your parent or at the school office.");
        return await documents.CreateAsync(new DocumentRequestDto(s.Id, request.Type, request.Purpose), user.Role ?? "parent", ct);
    }

    public async Task<PrintableCertificateDto> PrintDocumentAsync(int studentId, int documentId, CancellationToken ct = default)
    {
        var s = await OwnChildAsync(studentId, ct);
        return await documents.PrintableAsync(documentId, s.Id, ct);
    }

    /// <summary>What a student may change in their own portal: leave requests, certificate requests, feedback and their coursework.</summary>
    [GeneratedRegex(@"^/children/\d+/(leaves(/\d+/cancel)?|documents|feedback|lms/lessons/\d+/(complete|view)|lms/assignments/\d+/(submit|file)|lms/quizzes/\d+/attempts)$")]
    private static partial Regex StudentWrites();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T")]
    private static partial Regex IsoTimestamp();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex IsoDay();
}
