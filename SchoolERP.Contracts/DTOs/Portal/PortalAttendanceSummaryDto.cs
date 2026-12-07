namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Attendance over the last 30 days; percentage is null with no marks.</summary>
public sealed record PortalAttendanceSummaryDto(int Days, int Present, int Late, int Absent, double? Percentage);
