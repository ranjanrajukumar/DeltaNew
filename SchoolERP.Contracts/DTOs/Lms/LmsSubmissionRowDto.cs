namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A student's submission (all null when not submitted); the score is the stored decimal as text.</summary>
public sealed record LmsSubmissionRowDto(
    int StudentId, string AdmissionNo, string Name, string? Response, string? ResourceUrl, string? AttachmentName, int? AttachmentSize,
    DateTime? SubmittedAt, bool IsLate, string? Score, string? Feedback, DateTime? GradedAt);
