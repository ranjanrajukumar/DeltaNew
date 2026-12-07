namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>One activity's turnout in the participation summary.</summary>
public sealed record ActivityTurnoutDto(int Id, string Title, string? KindLabel, DateOnly StartDate, string Status, int Registered, int Attended, double? TurnoutPercent);
