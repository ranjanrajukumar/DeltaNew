using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fees/payments/{paymentId}/refund.</summary>
public sealed record FeeRefundRequestDto(decimal? Amount, string? Reason);
