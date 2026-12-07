namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>{ status }: planned|open|completed|cancelled, along the allowed moves.</summary>
public sealed record ActivityStatusRequestDto(string? Status);
