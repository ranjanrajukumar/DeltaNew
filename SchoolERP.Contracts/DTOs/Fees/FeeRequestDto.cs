using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>A fee charge (POST and PUT /api/fees): FEE_FIELDS; the student never changes on an update.</summary>
public sealed record FeeRequestDto(int? StudentId, string? Title, decimal? Amount, DateOnly? DueDate);
