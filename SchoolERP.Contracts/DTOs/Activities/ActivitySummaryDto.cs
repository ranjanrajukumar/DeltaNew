namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>Participation across the school for a date range.</summary>
public sealed record ActivitySummaryDto(
    List<ActivityKindTotalDto> ByKind, List<ActivityTurnoutDto> Activities, List<ActiveStudentDto> MostActive, List<ActivityAchievementDto> Achievements);
