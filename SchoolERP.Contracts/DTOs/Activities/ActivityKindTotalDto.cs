namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>Per-kind totals in the participation summary.</summary>
public sealed record ActivityKindTotalDto(string Kind, string? Label, int Activities, int Participants, int Attended);
