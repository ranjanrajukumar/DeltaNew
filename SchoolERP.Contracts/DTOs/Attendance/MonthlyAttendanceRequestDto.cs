using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>{ month: 'YYYY-MM', changes: [{ id, date, status, note? }], reason? }: edits made on the monthly register.</summary>
public sealed record MonthlyAttendanceRequestDto(string? Month, List<MonthlyAttendanceChangeItemDto>? Changes, string? Reason);

/// <summary>One edit on the register: the student id, the day as 'YYYY-MM-DD', the new status and an optional note.</summary>
public sealed record MonthlyAttendanceChangeItemDto(int? Id, string? Date, string? Status, string? Note);
