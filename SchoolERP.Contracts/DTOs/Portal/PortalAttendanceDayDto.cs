namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>One day's mark (school attendance or the hostel roll call).</summary>
public sealed record PortalAttendanceDayDto(DateOnly Date, string Status);
