namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>{ note }: why a grievance is passed up a level.</summary>
public sealed record FeedbackEscalateRequestDto(string? Note);
