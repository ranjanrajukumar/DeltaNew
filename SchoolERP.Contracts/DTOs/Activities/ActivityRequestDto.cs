namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>An activity (create, or a partial update of what was sent): kind is event|celebration|competition|sport|field_trip|club.</summary>
public sealed record ActivityRequestDto(
    string? Kind, string? Title, string? Description, string? Venue, DateOnly? StartDate, DateOnly? EndDate, int? ClassId, int? Capacity,
    decimal? Fee, bool? RequiresConsent, string? Organizer);
