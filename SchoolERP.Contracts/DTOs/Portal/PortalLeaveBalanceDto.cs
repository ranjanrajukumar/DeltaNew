namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Days of one student leave type used this year against its yearly limit.</summary>
public sealed record PortalLeaveBalanceDto(int Id, string Name, int? YearlyDays, decimal Used);
