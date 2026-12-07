using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ month, changes: [{ id, date, status, note }] }: edits made on the staff register for one month.</summary>
public sealed record StaffMonthlyAttendanceRequestDto(string? Month, List<StaffMonthlyChangeDto?>? Changes);
