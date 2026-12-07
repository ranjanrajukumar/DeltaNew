namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A lesson: optional module of the same course, notes, video and resource links, order and visibility.</summary>
public sealed record LmsLessonRequestDto(
    double? ModuleId, string? Title, string? Content, string? VideoUrl, string? ResourceUrl, double? Sequence, bool? Published);
