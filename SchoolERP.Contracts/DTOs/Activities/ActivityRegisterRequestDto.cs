namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>{ studentIds: [] } or { classId }: who to register.</summary>
public sealed record ActivityRegisterRequestDto(List<int>? StudentIds, int? ClassId);
