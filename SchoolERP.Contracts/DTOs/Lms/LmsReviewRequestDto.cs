namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A teacher's review of a quiz attempt: points for each written question (by question id) and feedback.</summary>
public sealed record LmsReviewRequestDto(Dictionary<string, double?>? QuestionScores, string? Feedback);
