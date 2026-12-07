namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The student's submission; the score is the stored decimal as text (e.g. "18.00"), as the Node app sent it.</summary>
public sealed record LmsStudentSubmissionDto(
    string Response, string? ResourceUrl, string? AttachmentName, int? AttachmentSize, DateTime SubmittedAt, bool IsLate, string? Score,
    string? Feedback, DateTime? GradedAt);
