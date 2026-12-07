using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>{ date: 'YYYY-MM-DD', records: [{ studentId, status, arrivalTime?, note? }], reason? }: a day's marks.</summary>
public sealed record AttendanceSaveRequestDto(string? Date, List<AttendanceRecordItemDto>? Records, string? Reason);

/// <summary>One student's mark for the day; arrivalTime is text like 08:15.</summary>
public sealed record AttendanceRecordItemDto(int? StudentId, string? Status, string? ArrivalTime, string? Note);
