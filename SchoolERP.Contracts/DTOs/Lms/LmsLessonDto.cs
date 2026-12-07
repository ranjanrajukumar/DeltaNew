namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A lesson with its module and attachment details (the file itself is downloaded separately).</summary>
public sealed record LmsLessonDto(
    int Id, int CourseId, int? ModuleId, string? ModuleTitle, int? ModuleSequence, string Title, string? Content, string? VideoUrl,
    string? ResourceUrl, int Sequence, bool Published, string? AttachmentName, string? AttachmentMime, int? AttachmentSize, bool HasAttachment);
