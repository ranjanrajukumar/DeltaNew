using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams/revaluations: the student must have a mark in that exam and subject.</summary>
public sealed record RevaluationRequestDto(int? ExamId, int? StudentId, int? SubjectId, string? Reason);
