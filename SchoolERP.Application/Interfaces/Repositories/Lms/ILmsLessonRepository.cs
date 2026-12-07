using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Lessons (lms_lessons), their parts (lms_lesson_parts) and each student's progress (lms_progress).</summary>
public interface ILmsLessonRepository : IRepository<LmsLesson>
{
    /// <summary>The course's lessons with their module, in order, without the legacy base64 data (read-only).</summary>
    Task<List<LmsLesson>> ListForCourseAsync(int courseId, CancellationToken ct = default);

    /// <summary>Published lessons outside a module or in one of these published modules, with module, in order, without data (read-only).</summary>
    Task<List<LmsLesson>> PublishedForLearnerAsync(int courseId, IReadOnlyCollection<int> publishedModuleIds, CancellationToken ct = default);

    Task<LmsLesson?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>The lesson with its file data (read-only).</summary>
    Task<LmsLesson?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>The lesson without its file data (read-only).</summary>
    Task<LmsLesson?> GetHeaderAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>A published lesson of a published course of this class (read-only, with its file data).</summary>
    Task<LmsLesson?> LearnerLessonAsync(int id, int? classId, CancellationToken ct = default);

    Task<int> CountByModuleAsync(int moduleId, CancellationToken ct = default);

    Task<List<int>> PublishedIdsAsync(int courseId, CancellationToken ct = default);

    /// <summary>The course's lessons that hold a stored file, tracked.</summary>
    Task<List<LmsLesson>> WithFilesOfCourseAsync(int courseId, CancellationToken ct = default);

    // ---- parts

    /// <summary>The lesson's parts in order (read-only).</summary>
    Task<List<LmsLessonPart>> PartsAsync(int lessonId, CancellationToken ct = default);

    /// <summary>The published parts of these lessons in order (read-only).</summary>
    Task<List<LmsLessonPart>> PublishedPartsAsync(IReadOnlyCollection<int> lessonIds, CancellationToken ct = default);

    Task<LmsLessonPart?> FindPartAsync(int id, int lessonId, CancellationToken ct = default);

    Task<LmsLessonPart?> GetPartAsync(int id, int lessonId, CancellationToken ct = default);

    /// <summary>A published file part of a published lesson of a published course of this class, with its lesson (read-only).</summary>
    Task<LmsLessonPart?> LearnerFilePartAsync(int id, int? classId, CancellationToken ct = default);

    /// <summary>Parts that hold a stored file, of one lesson or of a whole course, tracked.</summary>
    Task<List<LmsLessonPart>> PartsWithFilesAsync(int? lessonId, int? courseId, CancellationToken ct = default);

    void AddPart(LmsLessonPart part);

    void RemovePart(LmsLessonPart part);

    // ---- progress

    /// <summary>Progress rows of these students for these lessons (read-only).</summary>
    Task<List<LmsProgress>> ProgressAsync(IReadOnlyCollection<int> studentIds, IReadOnlyCollection<int> lessonIds, CancellationToken ct = default);

    Task<LmsProgress?> FindProgressAsync(int studentId, int lessonId, CancellationToken ct = default);

    void AddProgress(LmsProgress progress);
}
