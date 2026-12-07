using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ remarks }: approving or rejecting a staff leave request.</summary>
public sealed record StaffLeaveDecisionRequestDto(string? Remarks);
