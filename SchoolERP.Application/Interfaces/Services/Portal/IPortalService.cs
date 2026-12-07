using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Activities;
using SchoolERP.Contracts.DTOs.Communication;
using SchoolERP.Contracts.DTOs.Documents;
using SchoolERP.Contracts.DTOs.Portal;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// The parent and student portal (portal.routes.js). Scoped per request: <see cref="AuthorizeAsync"/> resolves who is signed in and
/// the only students they may see (a parent's linked children, or a student's own record); every child endpoint then checks the
/// child is one of them, and a child that is not looks exactly like one that does not exist (404).
/// </summary>
public interface IPortalService
{
    /// <summary>
    /// Resolves the viewer's children. A student's portal is read-only except for the few requests they may make themselves
    /// (<paramref name="path"/> is relative to /api/portal).
    /// </summary>
    Task AuthorizeAsync(string method, string path, CancellationToken ct = default);

    /// <summary>One of the viewer's students with their class (portal.shared.js ownChild); 404 "Student not found" otherwise.</summary>
    Task<Student> ChildAsync(int studentId, CancellationToken ct = default);

    Task<List<PortalChildDto>> ChildrenAsync(CancellationToken ct = default);
    Task<Photo> PhotoAsync(int studentId, CancellationToken ct = default);
    Task<PortalProfileDto> ProfileAsync(int studentId, CancellationToken ct = default);
    Task<PortalLibraryDto> LibraryAsync(int studentId, CancellationToken ct = default);
    Task<List<PortalOnlineClassDto>> OnlineClassesAsync(int studentId, CancellationToken ct = default);
    Task<PortalTransportDto?> TransportAsync(int studentId, CancellationToken ct = default);
    Task<RouteBusDto?> BusLocationAsync(int studentId, CancellationToken ct = default);

    /// <summary>A <see cref="PortalHostelDto"/>, or { allocated: false } for a day scholar.</summary>
    Task<object> HostelAsync(int studentId, CancellationToken ct = default);
    Task<List<PortalMealDto>> HostelMealsAsync(int studentId, CancellationToken ct = default);
    Task<List<PortalAttendanceDayDto>> HostelAttendanceAsync(int studentId, string? from, string? to, CancellationToken ct = default);
    Task<List<PortalVisitorDto>> HostelVisitorsAsync(int studentId, CancellationToken ct = default);

    Task<List<PortalMessageDto>> MessagesAsync(int studentId, CancellationToken ct = default);
    Task<List<JsonObject>> NoticesAsync(CancellationToken ct = default);
    Task<PortalOverviewDto> OverviewAsync(int studentId, CancellationToken ct = default);

    /// <summary>{ fees, payments }</summary>
    Task<object> FeesAsync(int studentId, CancellationToken ct = default);
    Task<List<PortalAttendanceDayDto>> AttendanceAsync(int studentId, string? from, string? to, CancellationToken ct = default);
    Task<List<JsonObject>> ResultsAsync(int studentId, CancellationToken ct = default);
    Task<JsonObject> ReportCardAsync(int studentId, int examId, CancellationToken ct = default);

    Task<List<JsonObject>> RevaluationsAsync(int studentId, CancellationToken ct = default);
    Task<int> RequestRevaluationAsync(int studentId, PortalRevaluationRequestDto request, CancellationToken ct = default);

    Task<List<PortalLeaveTypeDto>> LeaveTypesAsync(CancellationToken ct = default);
    Task<List<PortalLeaveBalanceDto>> LeaveBalanceAsync(int studentId, CancellationToken ct = default);
    Task<List<JsonObject>> LeavesAsync(int studentId, CancellationToken ct = default);
    Task<int> ApplyLeaveAsync(int studentId, PortalLeaveRequestDto request, CancellationToken ct = default);
    Task CancelLeaveAsync(int studentId, int leaveId, CancellationToken ct = default);

    Task<List<JsonObject>> HomeworkAsync(int studentId, CancellationToken ct = default);
    Task<List<JsonObject>> MaterialsAsync(int studentId, CancellationToken ct = default);
    Task<List<PortalSyllabusSubjectDto>> SyllabusAsync(int studentId, CancellationToken ct = default);
    Task<List<JsonObject>> CalendarAsync(string? from, string? to, CancellationToken ct = default);
    Task<List<PortalTimetableSlotDto>> TimetableAsync(int studentId, CancellationToken ct = default);

    // activities, feedback and certificates
    Task<List<StudentActivityDto>> ActivitiesAsync(int studentId, CancellationToken ct = default);

    /// <summary>The parent's answer to a trip consent: given or declined.</summary>
    Task SetConsentAsync(int studentId, int activityId, string? consent, CancellationToken ct = default);
    Task<List<FeedbackResponseDto>> FeedbackAsync(int studentId, CancellationToken ct = default);
    Task<FeedbackSubmittedDto> SubmitFeedbackAsync(int studentId, FeedbackRequestDto request, CancellationToken ct = default);
    Task<List<DocumentResponseDto>> DocumentsAsync(int studentId, CancellationToken ct = default);

    /// <summary>A certificate request for the child; a student cannot ask for their own transfer certificate.</summary>
    Task<int> RequestDocumentAsync(int studentId, PortalDocumentRequestDto request, CancellationToken ct = default);
    Task<PrintableCertificateDto> PrintDocumentAsync(int studentId, int documentId, CancellationToken ct = default);
}
