namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>The title and fields of the student or staff card.</summary>
public sealed record IdCardPartDto(string? Title, List<string>? Fields);
