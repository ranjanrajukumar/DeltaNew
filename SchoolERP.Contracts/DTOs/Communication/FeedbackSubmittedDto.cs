namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>A new ticket and the level it starts at.</summary>
public sealed record FeedbackSubmittedDto(int Id, string TicketNo, int Level, string LevelLabel);
