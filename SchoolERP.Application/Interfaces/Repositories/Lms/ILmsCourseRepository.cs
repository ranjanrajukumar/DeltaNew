using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>LMS courses (lms_courses) with their enrollments and announcements, and the class/teacher facts that decide who manages them.</summary>
public interface ILmsCourseRepository : IRepository<LmsCourse>
{
    Task<bool> IsClassTeacherAsync(int classId, int staffId, CancellationToken ct = default);

    /// <summary>Whether the staff member teaches this subject in this class (class_subjects).</summary>
    Task<bool> TeachesAsync(int classId, int subjectId, int staffId, CancellationToken ct = default);

    Task<bool> ClassSubjectExistsAsync(int classId, int subjectId, CancellationToken ct = default);

    /// <summary>The class/subject pairs the staff member teaches (read-only).</summary>
    Task<List<ClassSubject>> TeachingLinksAsync(int staffId, CancellationToken ct = default);

    Task<List<int>> ClassTeacherClassIdsAsync(int staffId, CancellationToken ct = default);

    /// <summary>Every course with class and subject, newest first (read-only).</summary>
    Task<List<LmsCourse>> ListWithNamesAsync(CancellationToken ct = default);

    /// <summary>Published courses of the class among these ids, with class and subject, by id (read-only).</summary>
    Task<List<LmsCourse>> PublishedForLearnerAsync(IReadOnlyCollection<int> ids, int? classId, CancellationToken ct = default);

    /// <summary>Lessons per course (all lessons, published or not).</summary>
    Task<Dictionary<int, int>> LessonCountsAsync(IReadOnlyCollection<int> courseIds, CancellationToken ct = default);

    /// <summary>Active enrollments per course.</summary>
    Task<Dictionary<int, int>> ActiveEnrollmentCountsAsync(IReadOnlyCollection<int> courseIds, CancellationToken ct = default);

    Task<bool> TitleTakenAsync(int classId, int subjectId, string title, int? exceptId, CancellationToken ct = default);

    Task<int?> ClassIdOfAsync(int courseId, CancellationToken ct = default);

    // ---- students and enrollments

    Task<List<int>> ActiveStudentIdsOfClassAsync(int classId, CancellationToken ct = default);

    /// <summary>Active students, optionally only of one class, by last then first name (read-only).</summary>
    Task<List<Student>> ActiveStudentsAsync(IReadOnlyCollection<int>? ids, int? classId, CancellationToken ct = default);

    Task<int> CountActiveStudentsInClassAsync(IReadOnlyCollection<int> ids, int classId, CancellationToken ct = default);

    /// <summary>Every enrollment row of the course, active or not, tracked.</summary>
    Task<List<LmsEnrollment>> EnrollmentsAsync(int courseId, CancellationToken ct = default);

    void AddEnrollments(IEnumerable<LmsEnrollment> enrollments);

    Task<List<int>> ActiveEnrollmentStudentIdsAsync(int courseId, CancellationToken ct = default);

    Task<List<int>> ActiveEnrollmentCourseIdsAsync(int studentId, CancellationToken ct = default);

    Task<bool> IsEnrolledAsync(int studentId, int courseId, CancellationToken ct = default);

    // ---- announcements

    /// <summary>The course's announcements, newest first (read-only).</summary>
    Task<List<LmsAnnouncement>> AnnouncementsAsync(int courseId, bool publishedOnly, CancellationToken ct = default);

    Task<LmsAnnouncement?> FindAnnouncementAsync(int id, int courseId, CancellationToken ct = default);

    void AddAnnouncement(LmsAnnouncement announcement);

    void RemoveAnnouncement(LmsAnnouncement announcement);
}
