using SchoolERP.Contracts.DTOs.Activities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Events, celebrations, competitions, sports, field trips and clubs (activities.service.js): the activity list and its status moves,
/// registering students within capacity, attendance, results, parental consent, billing the fee, and participation reports.
/// </summary>
public interface IActivityService
{
    /// <summary>?kind=&amp;status=&amp;classId=&amp;from=&amp;to= (dates YYYY-MM-DD)</summary>
    Task<List<ActivityResponseDto>> ListAsync(string? kind, string? status, int? classId, string? from, string? to, CancellationToken ct = default);
    Task<ActivitySummaryDto> SummaryAsync(string? from, string? to, CancellationToken ct = default);
    Task<int> CreateAsync(ActivityRequestDto request, CancellationToken ct = default);
    Task UpdateAsync(int id, ActivityRequestDto request, CancellationToken ct = default);
    Task SetStatusAsync(int id, string? status, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    Task<ActivityParticipantsDto> ParticipantsAsync(int id, CancellationToken ct = default);
    Task<ActivityRegisterResultDto> RegisterAsync(int id, ActivityRegisterRequestDto request, CancellationToken ct = default);
    Task WithdrawAsync(int id, int studentId, CancellationToken ct = default);
    Task<int> MarkAttendanceAsync(int id, IReadOnlyList<ActivityAttendanceRecordDto?>? records, CancellationToken ct = default);
    Task SetResultAsync(int id, int studentId, ActivityResultRequestDto request, CancellationToken ct = default);

    /// <summary>Consent from the parent (portal) or from staff holding the signed form: given, declined or pending.</summary>
    Task SetConsentAsync(int id, int studentId, string? consent, CancellationToken ct = default);
    Task<ActivityBillResultDto> BillAsync(int id, CancellationToken ct = default);

    /// <summary>What a student has taken part in, newest first (student profile and parent portal).</summary>
    Task<List<StudentActivityDto>> ForStudentAsync(int studentId, CancellationToken ct = default);
}
