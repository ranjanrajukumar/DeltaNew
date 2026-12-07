namespace SchoolERP.Contracts.DTOs.Common;

/// <summary>{ month: YYYY-MM, dueDate? }: bills a month of transport or hostel fees through the normal fee flow.</summary>
public sealed record MonthlyFeesRequestDto(string? Month, DateOnly? DueDate);
