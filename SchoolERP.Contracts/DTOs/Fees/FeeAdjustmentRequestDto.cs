using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fees/{id}/adjustments: kind is discount or fine.</summary>
public sealed record FeeAdjustmentRequestDto(string? Kind, decimal? Amount, string? Reason);
