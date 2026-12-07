namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>An activity with its class, the statuses it can move to, and participant counts.</summary>
public sealed record ActivityResponseDto(
    int Id, string Kind, string? KindLabel, string Title, string? Description, string? Venue, DateOnly StartDate, DateOnly EndDate, int? ClassId,
    string? ClassName, int? Capacity, decimal Fee, bool RequiresConsent, string Status, string? Organizer, List<string> NextStatuses,
    int Registered, int Attended, int ConsentPending);
