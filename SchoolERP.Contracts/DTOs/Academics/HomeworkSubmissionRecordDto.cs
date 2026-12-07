namespace SchoolERP.Contracts.DTOs.Academics;

/// <summary>One student's submission: status is one of the submission statuses; marks and remarks are optional.</summary>
public sealed record HomeworkSubmissionRecordDto(int? StudentId, string? Status, decimal? Marks, string? Remarks);
