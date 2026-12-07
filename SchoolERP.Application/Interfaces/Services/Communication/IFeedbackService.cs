using SchoolERP.Contracts.DTOs.Communication;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Feedback and grievances (feedback.service.js). A grievance climbs a ladder: 1 = the student's class teacher (or a staff member's
/// department head), 2 = the school office, 3 = the principal; feedback goes straight to the office. Untouched grievances move up
/// automatically after the configured number of days.
/// </summary>
public interface IFeedbackService
{
    IReadOnlyList<string> Categories { get; }

    Task<FeedbackMetaDto> MetaAsync(CancellationToken ct = default);

    /// <summary>Admin: everything. A level-1 handler: what is waiting with them. Anyone: what they sent.</summary>
    Task<List<FeedbackResponseDto>> ListAsync(string? kind, string? status, CancellationToken ct = default);

    /// <summary>What the signed-in portal user sent (optionally about one child).</summary>
    Task<List<FeedbackResponseDto>> OwnAsync(int? studentId, CancellationToken ct = default);

    /// <summary>Saves a new item from the signed-in user; <paramref name="senderRole"/> is staff, parent or student.</summary>
    Task<FeedbackSubmittedDto> SubmitAsync(FeedbackRequestDto request, int? studentId, string senderRole, CancellationToken ct = default);

    Task RespondAsync(int id, FeedbackRespondRequestDto request, CancellationToken ct = default);

    Task EscalateAsync(int id, FeedbackEscalateRequestDto request, CancellationToken ct = default);
}
