namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>One staff member's mark for the day.</summary>
public sealed record StaffAttendanceMarkDto(int? StaffId, string? Status);
