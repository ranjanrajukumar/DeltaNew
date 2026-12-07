using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams/apply-pattern: the classes to give their board's yearly exams.</summary>
public sealed record ExamPatternRequestDto(List<int>? ClassIds);
