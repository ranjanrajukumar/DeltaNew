using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fees/late-fines: the flat late fee.</summary>
public sealed record FeeLateFinesRequestDto(decimal? Amount);
