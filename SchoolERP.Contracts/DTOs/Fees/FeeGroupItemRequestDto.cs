using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fee-groups/{id}/items.</summary>
public sealed record FeeGroupItemRequestDto(string? Title, decimal? Amount, DateOnly? DueDate);
