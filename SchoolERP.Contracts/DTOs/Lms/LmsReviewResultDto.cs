namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>{ ok, score, maxScore } after a review.</summary>
public sealed record LmsReviewResultDto(bool Ok, double Score, double MaxScore);
