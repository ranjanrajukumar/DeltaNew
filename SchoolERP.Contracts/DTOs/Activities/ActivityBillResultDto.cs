namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>Fees billed for an activity: created now, skipped (already billed).</summary>
public sealed record ActivityBillResultDto(int Created, int Skipped);
