namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>{ leaveTypeId, fromDate, toDate, reason }: a leave request a parent or student makes for the child.</summary>
public sealed record PortalLeaveRequestDto(int? LeaveTypeId, string? FromDate, string? ToDate, string? Reason);
