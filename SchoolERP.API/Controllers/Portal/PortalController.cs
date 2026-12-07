using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Activities;
using SchoolERP.Contracts.DTOs.Communication;
using SchoolERP.Contracts.DTOs.Portal;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/portal (portal.routes.js): what parents and students see. Only parents and students reach it (ApiAccessMiddleware);
/// <see cref="PortalAccessAttribute"/> resolves their children first. The LMS pages are in <see cref="PortalLmsController"/>.
/// </summary>
[ApiController]
[Route("api/portal")]
[PortalAccess]
public sealed class PortalController(IPortalService portal) : ControllerBase
{
    /// <summary>res.json(null) writes null; Ok(null) would answer 204.</summary>
    private ContentResult JsonNull() => Content("null", "application/json; charset=utf-8");

    private IActionResult OkOrNull(object? value) => value is null ? JsonNull() : Ok(value);

    [HttpGet("children")]
    public async Task<IActionResult> Children(CancellationToken ct) => Ok(await portal.ChildrenAsync(ct));

    /// <summary>The child's photo, like /api/photos/student/:id but open to the parent/student it belongs to.</summary>
    [HttpGet("children/{studentId:int}/photo")]
    public async Task<IActionResult> Photo(int studentId, CancellationToken ct)
    {
        var photo = await portal.PhotoAsync(studentId, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-cache";
        return File(Convert.FromBase64String(photo.Data), photo.MimeType);
    }

    [HttpGet("children/{studentId:int}/profile")]
    public async Task<IActionResult> Profile(int studentId, CancellationToken ct) => Ok(await portal.ProfileAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/library")]
    public async Task<IActionResult> Library(int studentId, CancellationToken ct) => Ok(await portal.LibraryAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/online-classes")]
    public async Task<IActionResult> OnlineClasses(int studentId, CancellationToken ct) => Ok(await portal.OnlineClassesAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/transport")]
    public async Task<IActionResult> Transport(int studentId, CancellationToken ct) => OkOrNull(await portal.TransportAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/bus-location")]
    public async Task<IActionResult> BusLocation(int studentId, CancellationToken ct) => OkOrNull(await portal.BusLocationAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/hostel")]
    public async Task<IActionResult> Hostel(int studentId, CancellationToken ct) => Ok(await portal.HostelAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/hostel/meals")]
    public async Task<IActionResult> HostelMeals(int studentId, CancellationToken ct) => Ok(await portal.HostelMealsAsync(studentId, ct));

    /// <summary>?from=&amp;to= (default: the last 30 days)</summary>
    [HttpGet("children/{studentId:int}/hostel/attendance")]
    public async Task<IActionResult> HostelAttendance(int studentId, [FromQuery] string? from, [FromQuery] string? to, CancellationToken ct) =>
        Ok(await portal.HostelAttendanceAsync(studentId, from, to, ct));

    [HttpGet("children/{studentId:int}/hostel/visitors")]
    public async Task<IActionResult> HostelVisitors(int studentId, CancellationToken ct) => Ok(await portal.HostelVisitorsAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/messages")]
    public async Task<IActionResult> Messages(int studentId, CancellationToken ct) => Ok(await portal.MessagesAsync(studentId, ct));

    [HttpGet("notices")]
    public async Task<IActionResult> Notices(CancellationToken ct) => Ok(await portal.NoticesAsync(ct));

    [HttpGet("children/{studentId:int}/overview")]
    public async Task<IActionResult> Overview(int studentId, CancellationToken ct) => Ok(await portal.OverviewAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/fees")]
    public async Task<IActionResult> Fees(int studentId, CancellationToken ct) => Ok(await portal.FeesAsync(studentId, ct));

    /// <summary>?from=&amp;to= (default: this month so far)</summary>
    [HttpGet("children/{studentId:int}/attendance")]
    public async Task<IActionResult> Attendance(int studentId, [FromQuery] string? from, [FromQuery] string? to, CancellationToken ct) =>
        Ok(await portal.AttendanceAsync(studentId, from, to, ct));

    [HttpGet("children/{studentId:int}/results")]
    public async Task<IActionResult> Results(int studentId, CancellationToken ct) => Ok(await portal.ResultsAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/report-card/{examId:int}")]
    public async Task<IActionResult> ReportCard(int studentId, int examId, CancellationToken ct) => Ok(await portal.ReportCardAsync(studentId, examId, ct));

    [HttpGet("children/{studentId:int}/revaluations")]
    public async Task<IActionResult> Revaluations(int studentId, CancellationToken ct) => Ok(await portal.RevaluationsAsync(studentId, ct));

    /// <summary>{ examId, subjectId, reason }</summary>
    [HttpPost("children/{studentId:int}/revaluations")]
    public async Task<IActionResult> RequestRevaluation(
        int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PortalRevaluationRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await portal.RequestRevaluationAsync(studentId, request.OrEmpty(), ct) });

    [HttpGet("leave-types")]
    public async Task<IActionResult> LeaveTypes(CancellationToken ct) => Ok(await portal.LeaveTypesAsync(ct));

    [HttpGet("children/{studentId:int}/leave-balance")]
    public async Task<IActionResult> LeaveBalance(int studentId, CancellationToken ct) => Ok(await portal.LeaveBalanceAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/leaves")]
    public async Task<IActionResult> Leaves(int studentId, CancellationToken ct) => Ok(await portal.LeavesAsync(studentId, ct));

    /// <summary>{ leaveTypeId, fromDate, toDate, reason }</summary>
    [HttpPost("children/{studentId:int}/leaves")]
    public async Task<IActionResult> ApplyLeave(
        int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PortalLeaveRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await portal.ApplyLeaveAsync(studentId, request.OrEmpty(), ct) });

    [HttpPost("children/{studentId:int}/leaves/{id:int}/cancel")]
    public async Task<IActionResult> CancelLeave(int studentId, int id, CancellationToken ct)
    {
        await portal.CancelLeaveAsync(studentId, id, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("children/{studentId:int}/homework")]
    public async Task<IActionResult> Homework(int studentId, CancellationToken ct) => Ok(await portal.HomeworkAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/materials")]
    public async Task<IActionResult> Materials(int studentId, CancellationToken ct) => Ok(await portal.MaterialsAsync(studentId, ct));

    [HttpGet("children/{studentId:int}/syllabus")]
    public async Task<IActionResult> Syllabus(int studentId, CancellationToken ct) => Ok(await portal.SyllabusAsync(studentId, ct));

    /// <summary>?from=&amp;to= (default: today to 60 days on)</summary>
    [HttpGet("calendar")]
    public async Task<IActionResult> Calendar([FromQuery] string? from, [FromQuery] string? to, CancellationToken ct) =>
        Ok(await portal.CalendarAsync(from, to, ct));

    [HttpGet("children/{studentId:int}/timetable")]
    public async Task<IActionResult> Timetable(int studentId, CancellationToken ct) => Ok(await portal.TimetableAsync(studentId, ct));

    // ---- activities and trip consent

    [HttpGet("children/{studentId:int}/activities")]
    public async Task<IActionResult> Activities(int studentId, CancellationToken ct) => Ok(await portal.ActivitiesAsync(studentId, ct));

    /// <summary>{ consent: given|declined }</summary>
    [HttpPut("children/{studentId:int}/activities/{activityId:int}/consent")]
    public async Task<IActionResult> Consent(
        int studentId, int activityId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityConsentRequestDto? request, CancellationToken ct)
    {
        await portal.SetConsentAsync(studentId, activityId, request.OrEmpty().Consent, ct);
        return Ok(new { ok = true });
    }

    // ---- feedback and grievances

    [HttpGet("children/{studentId:int}/feedback")]
    public async Task<IActionResult> Feedback(int studentId, CancellationToken ct) => Ok(await portal.FeedbackAsync(studentId, ct));

    /// <summary>{ kind, category, subject, details, rating?, anonymous? }</summary>
    [HttpPost("children/{studentId:int}/feedback")]
    public async Task<IActionResult> SubmitFeedback(
        int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeedbackRequestDto? request, CancellationToken ct) =>
        StatusCode(201, await portal.SubmitFeedbackAsync(studentId, request.OrEmpty(), ct));

    [HttpGet("feedback-meta")]
    public async Task<IActionResult> FeedbackMeta([FromServices] IFeedbackService feedback, CancellationToken ct) => Ok(await feedback.MetaAsync(ct));

    [HttpGet("feedback-categories")]
    public IActionResult FeedbackCategories([FromServices] IFeedbackService feedback) => Ok(feedback.Categories);

    // ---- certificates

    [HttpGet("children/{studentId:int}/documents")]
    public async Task<IActionResult> Documents(int studentId, CancellationToken ct) => Ok(await portal.DocumentsAsync(studentId, ct));

    /// <summary>{ type, purpose? }</summary>
    [HttpPost("children/{studentId:int}/documents")]
    public async Task<IActionResult> RequestDocument(
        int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PortalDocumentRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await portal.RequestDocumentAsync(studentId, request.OrEmpty(), ct) });

    [HttpGet("children/{studentId:int}/documents/{id:int}/print")]
    public async Task<IActionResult> PrintDocument(int studentId, int id, CancellationToken ct) => Ok(await portal.PrintDocumentAsync(studentId, id, ct));
}
