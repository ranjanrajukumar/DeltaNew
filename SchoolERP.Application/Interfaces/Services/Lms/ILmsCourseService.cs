using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// LMS courses for staff (lms.service.js): the course list, creating and editing courses (tags from the tag master, banner, certificate),
/// enrollments, modules, announcements and the gradebook. Teachers manage only courses of their classes and subjects.
/// </summary>
public interface ILmsCourseService
{
    Task<List<LmsCourseListItemDto>> ListCoursesAsync(CancellationToken ct = default);
    Task<int> CreateCourseAsync(LmsCourseRequestDto request, CancellationToken ct = default);
    Task UpdateCourseAsync(int id, LmsCourseRequestDto request, CancellationToken ct = default);

    /// <summary>Deletes the course with everything in it and removes its stored files.</summary>
    Task DeleteCourseAsync(int id, CancellationToken ct = default);

    Task<List<LmsEnrollmentRowDto>> EnrollmentsAsync(int courseId, CancellationToken ct = default);

    /// <summary>Makes exactly these students (active, of the course's class) the enrolled ones.</summary>
    Task<LmsEnrollmentsSavedDto> SaveEnrollmentsAsync(int courseId, IReadOnlyList<double>? studentIds, CancellationToken ct = default);

    Task<List<JsonObject>> ListModulesAsync(int courseId, CancellationToken ct = default);

    /// <summary>Creates a module, or updates <paramref name="moduleId"/>; returns its id.</summary>
    Task<int> SaveModuleAsync(int courseId, LmsModuleRequestDto request, int? moduleId = null, CancellationToken ct = default);
    Task DeleteModuleAsync(int courseId, int moduleId, CancellationToken ct = default);

    Task<List<JsonObject>> ListAnnouncementsAsync(int courseId, CancellationToken ct = default);
    Task<int> CreateAnnouncementAsync(int courseId, LmsAnnouncementRequestDto request, CancellationToken ct = default);
    Task DeleteAnnouncementAsync(int courseId, int announcementId, CancellationToken ct = default);

    /// <summary>Lesson progress, assignment scores and quiz results of every enrolled active student.</summary>
    Task<LmsGradebookDto> GradebookAsync(int courseId, CancellationToken ct = default);
}
