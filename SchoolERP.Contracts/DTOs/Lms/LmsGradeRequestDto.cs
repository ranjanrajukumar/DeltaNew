namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A grade for a submission: score (0 to the assignment's maximum) and feedback.</summary>
public sealed record LmsGradeRequestDto(double? Score, string? Feedback);
