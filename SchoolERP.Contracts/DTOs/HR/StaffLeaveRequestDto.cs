using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>A staff leave application. Dates and times stay text (YYYY-MM-DD / HH:mm) because the service compares them as text.</summary>
public sealed record StaffLeaveRequestDto(
    int? StaffId,
    int? LeaveTypeId,
    string? FromDate,
    string? ToDate,
    string? DayPart,
    string? FromTime,
    string? ToTime,
    string? Reason);
