namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>{ result, remarks }: an achievement such as "1st place".</summary>
public sealed record ActivityResultRequestDto(string? Result, string? Remarks);
