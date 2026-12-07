namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One part of a lesson: text, a video link, a web link or a file.</summary>
public sealed record LmsPartDto(
    int Id, int LessonId, string Kind, string Title, string? Content, string? Url, int Sequence, bool Published, string? AttachmentName,
    string? AttachmentMime, int? AttachmentSize, bool HasAttachment);
