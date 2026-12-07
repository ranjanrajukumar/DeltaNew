namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>An activity a student takes part in (student profile and parent portal).</summary>
public sealed record StudentActivityDto(
    int ActivityId, string Title, string Kind, string? KindLabel, DateOnly StartDate, DateOnly EndDate, string? Venue, decimal Fee,
    string ActivityStatus, bool RequiresConsent, string Status, string Consent, string? Result);
