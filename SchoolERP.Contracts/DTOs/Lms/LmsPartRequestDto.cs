namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A lesson part: kind text|video|link|file (fixed once created), title, text or link, order and visibility.</summary>
public sealed record LmsPartRequestDto(string? Kind, string? Title, string? Content, string? Url, double? Sequence, bool? Published);
