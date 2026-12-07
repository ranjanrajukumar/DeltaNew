namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course module: title, description, order (1 to 10000) and whether students see it.</summary>
public sealed record LmsModuleRequestDto(string? Title, string? Description, double? Sequence, bool? Published);
