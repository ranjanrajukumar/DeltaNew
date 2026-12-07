using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams/revaluations/{id}/accept (newMarks, remarks?) and /reject (remarks).</summary>
public sealed record RevaluationDecisionRequestDto(decimal? NewMarks, string? Remarks);
