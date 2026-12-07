using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>
/// A performance review (create or partial update; staffId is ignored on update). Ratings are whole numbers 1 to 5; they are
/// read as numbers (not whole numbers) so the service can answer 2.5 or 7 with its own message.
/// </summary>
public sealed record PerformanceReviewRequestDto(
    int? StaffId,
    string? Period,
    DateOnly? ReviewDate,
    string? Reviewer,
    double? Work,
    double? Punctuality,
    double? Teamwork,
    double? Initiative,
    string? Strengths,
    string? Improvements);
