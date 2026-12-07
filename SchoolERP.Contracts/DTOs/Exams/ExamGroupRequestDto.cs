using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams/groups: a result group for one class.</summary>
public sealed record ExamGroupRequestDto(int? ClassId, string? Name);
