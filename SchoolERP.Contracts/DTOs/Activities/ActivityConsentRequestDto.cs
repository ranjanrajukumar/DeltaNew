namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>{ consent }: given|declined (|pending, staff only).</summary>
public sealed record ActivityConsentRequestDto(string? Consent);
