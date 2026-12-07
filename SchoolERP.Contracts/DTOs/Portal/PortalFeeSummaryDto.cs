namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>What is still owed and how many fee items are overdue.</summary>
public sealed record PortalFeeSummaryDto(decimal Outstanding, int OverdueItems);
