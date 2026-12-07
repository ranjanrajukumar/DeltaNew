using System.Text.Json.Nodes;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// The LMS as a student sees it in the parent/student portal (lms.service.js student functions, portal.lms.routes.js): enrolled
/// courses with progress, files, lesson views and completion, assignment submission and quiz attempts. Only published content of a
/// published course the student is actively enrolled in is visible; anything else looks like it does not exist (404).
/// </summary>
public interface ILmsLearnerService
{
    Task<List<LmsStudentCourseDto>> CoursesAsync(Student student, CancellationToken ct = default);

    /// <summary>Every course's announcements, with the course title and subject.</summary>
    Task<List<JsonObject>> AnnouncementsAsync(Student student, CancellationToken ct = default);
    Task<List<JsonObject>> LessonsAsync(Student student, CancellationToken ct = default);
    Task<List<JsonObject>> AssignmentsAsync(Student student, CancellationToken ct = default);
    Task<List<JsonObject>> QuizzesAsync(Student student, CancellationToken ct = default);

    Task<FilesService.Download> ReadLessonFileAsync(Student student, int lessonId, CancellationToken ct = default);
    Task<FilesService.Download> ReadPartFileAsync(Student student, int partId, CancellationToken ct = default);
    Task<FilesService.Download> ReadMaterialFileAsync(Student student, int materialId, CancellationToken ct = default);
    Task<FilesService.Download> ReadAssignmentFileAsync(Student student, int assignmentId, CancellationToken ct = default);

    Task CompleteLessonAsync(Student student, int lessonId, CancellationToken ct = default);
    Task<LmsViewResultDto> RecordLessonViewAsync(Student student, int lessonId, CancellationToken ct = default);
    Task SubmitAssignmentAsync(Student student, int assignmentId, LmsSubmitRequestDto request, CancellationToken ct = default);
    Task<LmsUploadResultDto> UploadAssignmentFileAsync(Student student, int assignmentId, byte[] bytes, string? name, CancellationToken ct = default);
    Task<LmsQuizTakenDto> TakeQuizAsync(Student student, int quizId, IReadOnlyDictionary<string, LmsQuizAnswerDto?>? answers, CancellationToken ct = default);
}
