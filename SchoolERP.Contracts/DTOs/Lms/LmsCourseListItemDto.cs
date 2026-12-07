namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course in the staff list, with its lesson and active student counts.</summary>
public sealed record LmsCourseListItemDto(
    int Id, int ClassId, int SubjectId, string Title, string? Description, List<string> Tags, bool CertificateEnabled, string? BannerImage,
    bool Published, string? ClassName, string? SubjectName, string? CreatedByName, int LessonCount, int StudentCount);
