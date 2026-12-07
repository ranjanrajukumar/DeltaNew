namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>One edited cell of the staff register: the staff id, the day (YYYY-MM-DD) and the new status (note is read but unused for staff).</summary>
public sealed record StaffMonthlyChangeDto(int? Id, string? Date, string? Status, string? Note);
