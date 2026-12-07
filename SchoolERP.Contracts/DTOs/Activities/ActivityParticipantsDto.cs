namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>An activity and everyone registered for it.</summary>
public sealed record ActivityParticipantsDto(ActivityResponseDto Activity, List<ActivityParticipantDto> Participants);
