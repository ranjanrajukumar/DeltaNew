namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>One step in a ticket's history.</summary>
public sealed record FeedbackTimelineDto(string Action, int Level, string LevelLabel, string? Note, string? By, DateTime? At);
