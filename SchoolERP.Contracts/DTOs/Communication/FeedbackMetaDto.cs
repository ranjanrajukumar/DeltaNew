namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>The grievance ladder and the auto-escalation setting (0 = off).</summary>
public sealed record FeedbackMetaDto(List<FeedbackLevelDto> Levels, double EscalateAfterDays);
