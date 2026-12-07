namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The student's latest attempt at a quiz, question by question.</summary>
public sealed record LmsLatestAttemptDto(
    double Score, double MaxScore, string ReviewStatus, string? Feedback, DateTime CompletedAt, List<LmsAttemptResultDto> Questions);
