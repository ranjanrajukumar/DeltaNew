namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course material (Content Library): a file, a web link or a video link.</summary>
public sealed record LmsMaterialDto(
    int Id, int CourseId, string Kind, string Title, string? Description, string? Url, bool Published, string? AttachmentName,
    string? AttachmentMime, int? AttachmentSize, bool HasAttachment, DateTime CreatedAt);
