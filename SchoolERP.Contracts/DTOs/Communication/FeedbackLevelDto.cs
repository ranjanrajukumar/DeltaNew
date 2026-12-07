namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>One rung of the grievance ladder.</summary>
public sealed record FeedbackLevelDto(int Level, string Label, string Short);
