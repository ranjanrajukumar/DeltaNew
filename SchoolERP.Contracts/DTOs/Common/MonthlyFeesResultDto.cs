namespace SchoolERP.Contracts.DTOs.Common;

/// <summary>{ title, created, skipped }: what a monthly transport or hostel billing run did.</summary>
public sealed record MonthlyFeesResultDto(string Title, int Created, int Skipped);
