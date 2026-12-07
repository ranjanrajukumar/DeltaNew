using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fees/generate: bills the class fee structure (or one structure item) to its active students.</summary>
public sealed record FeeGenerateRequestDto(int? ClassId, int? StructureId);
