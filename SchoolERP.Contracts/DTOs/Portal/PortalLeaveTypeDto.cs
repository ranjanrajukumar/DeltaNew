namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A kind of leave a student can apply for.</summary>
public sealed record PortalLeaveTypeDto(int Id, string Name, int? YearlyDays, int? AutoApproveDays);
