using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>{ remarks? }: approving or rejecting a student leave.</summary>
public sealed record StudentLeaveDecisionRequestDto(string? Remarks);
