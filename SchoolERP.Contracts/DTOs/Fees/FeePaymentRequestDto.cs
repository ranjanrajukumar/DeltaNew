using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fees/{id}/payments: method is cash, card, upi or bank (cash when missing).</summary>
public sealed record FeePaymentRequestDto(decimal? Amount, string? Method, DateOnly? PaidOn);
