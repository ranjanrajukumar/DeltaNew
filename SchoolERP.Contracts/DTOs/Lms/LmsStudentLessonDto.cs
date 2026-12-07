namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A lesson as the student sees it: its published parts and the student's own progress.</summary>
public sealed record LmsStudentLessonDto(
    int Id, int CourseId, int? ModuleId, string? ModuleTitle, int? ModuleSequence, string Title, string? Content, string? VideoUrl,
    string? ResourceUrl, int Sequence, bool Published, string? AttachmentName, string? AttachmentMime, int? AttachmentSize, bool HasAttachment,
    List<LmsPartDto> Parts, DateTime? CompletedAt, DateTime? ViewedAt, int ViewCount);
