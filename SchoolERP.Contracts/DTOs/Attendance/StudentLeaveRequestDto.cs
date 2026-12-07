using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>
/// { studentId, leaveTypeId, fromDate, toDate, dayPart?, fromTime?, toTime?, reason }: a student leave recorded by staff.
/// Dates stay text ('YYYY-MM-DD', checked by the service) and times are text like 10:30.
/// </summary>
public sealed record StudentLeaveRequestDto(
    int? StudentId, int? LeaveTypeId, string? FromDate, string? ToDate, string? DayPart, string? FromTime, string? ToTime, string? Reason);
