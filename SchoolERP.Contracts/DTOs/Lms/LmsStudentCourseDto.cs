using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course as the enrolled student sees it: lessons with progress, materials, assignments, quizzes and announcements.</summary>
public sealed record LmsStudentCourseDto(
    int Id, int ClassId, int SubjectId, string Title, string? Description, List<string> Tags, bool CertificateEnabled, string? BannerImage,
    bool Published, string? ClassName, string? SubjectName, string? CreatedByName, LmsCertificateDto? Certificate,
    List<LmsStudentLessonDto> Lessons, List<LmsMaterialDto> Materials, int Completed, int Total, string Status, int CompletionPercent,
    List<LmsStudentAssignmentDto> Assignments, List<LmsStudentQuizDto> Quizzes, List<JsonObject> Announcements);
