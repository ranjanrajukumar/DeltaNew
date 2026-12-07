namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A published assignment with the student's own submission (null when not submitted).</summary>
public sealed record LmsStudentAssignmentDto(
    int Id, string Title, string? Instructions, DateOnly? DueOn, int MaxScore, bool Overdue, LmsStudentSubmissionDto? Submission);
