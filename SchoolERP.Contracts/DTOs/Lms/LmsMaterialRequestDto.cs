namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course material: kind file|link|video (fixed once created), title, description, link and visibility.</summary>
public sealed record LmsMaterialRequestDto(string? Kind, string? Title, string? Description, string? Url, bool? Published);
