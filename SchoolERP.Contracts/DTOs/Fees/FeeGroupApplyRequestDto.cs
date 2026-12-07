using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>POST /api/fee-groups/{id}/apply: bill also bills the items to the class's active students.</summary>
public sealed record FeeGroupApplyRequestDto(int? ClassId, bool? Bill);
