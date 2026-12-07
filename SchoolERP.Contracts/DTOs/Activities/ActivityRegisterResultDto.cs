namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>How many students were newly registered and how many were already on the list.</summary>
public sealed record ActivityRegisterResultDto(int Registered, int Skipped);
