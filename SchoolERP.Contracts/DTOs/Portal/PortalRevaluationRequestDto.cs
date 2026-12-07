namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>{ examId, subjectId, reason }: a parent querying a mark in the child's results.</summary>
public sealed record PortalRevaluationRequestDto(int? ExamId, int? SubjectId, string? Reason);
