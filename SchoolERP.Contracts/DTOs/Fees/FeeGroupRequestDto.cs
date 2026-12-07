using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>A fee group (POST and PUT /api/fee-groups).</summary>
public sealed record FeeGroupRequestDto(string? Name, string? Description);
