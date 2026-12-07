using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsCourseRepository(ApplicationDbContext db) : Repository<LmsCourse>(db), ILmsCourseRepository
{
    private DbSet<LmsEnrollment> Enrollments => Db.Set<LmsEnrollment>();
    private DbSet<LmsAnnouncement> Announcements => Db.Set<LmsAnnouncement>();
    private DbSet<Student> Students => Db.Set<Student>();

    public Task<bool> IsClassTeacherAsync(int classId, int staffId, CancellationToken ct = default) =>
        Db.Set<SchoolClass>().AnyAsync(c => c.Id == classId && c.ClassTeacherId == staffId, ct);

    public Task<bool> TeachesAsync(int classId, int subjectId, int staffId, CancellationToken ct = default) =>
        Db.Set<ClassSubject>().AnyAsync(x => x.ClassId == classId && x.SubjectId == subjectId && x.StaffId == staffId, ct);

    public Task<bool> ClassSubjectExistsAsync(int classId, int subjectId, CancellationToken ct = default) =>
        Db.Set<ClassSubject>().AnyAsync(x => x.ClassId == classId && x.SubjectId == subjectId, ct);

    public Task<List<ClassSubject>> TeachingLinksAsync(int staffId, CancellationToken ct = default) =>
        Db.Set<ClassSubject>().AsNoTracking().Where(x => x.StaffId == staffId).ToListAsync(ct);

    public Task<List<int>> ClassTeacherClassIdsAsync(int staffId, CancellationToken ct = default) =>
        Db.Set<SchoolClass>().Where(c => c.ClassTeacherId == staffId).Select(c => c.Id).ToListAsync(ct);

    public Task<List<LmsCourse>> ListWithNamesAsync(CancellationToken ct = default) =>
        Read.Include(c => c.SchoolClass).Include(c => c.Subject).OrderByDescending(c => c.Id).ToListAsync(ct);

    public Task<List<LmsCourse>> PublishedForLearnerAsync(IReadOnlyCollection<int> ids, int? classId, CancellationToken ct = default) =>
        Read.Include(c => c.SchoolClass).Include(c => c.Subject)
            .Where(c => ids.Contains(c.Id) && c.ClassId == classId && c.Published).OrderBy(c => c.Id).ToListAsync(ct);

    public Task<Dictionary<int, int>> LessonCountsAsync(IReadOnlyCollection<int> courseIds, CancellationToken ct = default) =>
        Db.Set<LmsLesson>().Where(l => courseIds.Contains(l.CourseId)).GroupBy(l => l.CourseId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<Dictionary<int, int>> ActiveEnrollmentCountsAsync(IReadOnlyCollection<int> courseIds, CancellationToken ct = default) =>
        Enrollments.Where(e => courseIds.Contains(e.CourseId) && e.Active).GroupBy(e => e.CourseId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<bool> TitleTakenAsync(int classId, int subjectId, string title, int? exceptId, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.ClassId == classId && c.SubjectId == subjectId && c.Title == title && (exceptId == null || c.Id != exceptId), ct);

    public Task<int?> ClassIdOfAsync(int courseId, CancellationToken ct = default) =>
        Set.Where(c => c.Id == courseId).Select(c => (int?)c.ClassId).FirstOrDefaultAsync(ct);

    public Task<List<int>> ActiveStudentIdsOfClassAsync(int classId, CancellationToken ct = default) =>
        Students.Where(s => s.ClassId == classId && s.Status == "active").Select(s => s.Id).ToListAsync(ct);

    public Task<List<Student>> ActiveStudentsAsync(IReadOnlyCollection<int>? ids, int? classId, CancellationToken ct = default) =>
        Students.AsNoTracking()
            .Where(s => s.Status == "active" && (ids == null || ids.Contains(s.Id)) && (classId == null || s.ClassId == classId))
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync(ct);

    public Task<int> CountActiveStudentsInClassAsync(IReadOnlyCollection<int> ids, int classId, CancellationToken ct = default) =>
        Students.CountAsync(s => ids.Contains(s.Id) && s.ClassId == classId && s.Status == "active", ct);

    public Task<List<LmsEnrollment>> EnrollmentsAsync(int courseId, CancellationToken ct = default) =>
        Enrollments.Where(e => e.CourseId == courseId).ToListAsync(ct);

    public void AddEnrollments(IEnumerable<LmsEnrollment> enrollments) => Enrollments.AddRange(enrollments);

    public Task<List<int>> ActiveEnrollmentStudentIdsAsync(int courseId, CancellationToken ct = default) =>
        Enrollments.Where(e => e.CourseId == courseId && e.Active).OrderBy(e => e.Id).Select(e => e.StudentId).ToListAsync(ct);

    public Task<List<int>> ActiveEnrollmentCourseIdsAsync(int studentId, CancellationToken ct = default) =>
        Enrollments.Where(e => e.StudentId == studentId && e.Active).Select(e => e.CourseId).ToListAsync(ct);

    public Task<bool> IsEnrolledAsync(int studentId, int courseId, CancellationToken ct = default) =>
        Enrollments.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId && e.Active, ct);

    public Task<List<LmsAnnouncement>> AnnouncementsAsync(int courseId, bool publishedOnly, CancellationToken ct = default) =>
        Announcements.AsNoTracking().Where(a => a.CourseId == courseId && (!publishedOnly || a.Published))
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id).ToListAsync(ct);

    public Task<LmsAnnouncement?> FindAnnouncementAsync(int id, int courseId, CancellationToken ct = default) =>
        Announcements.FirstOrDefaultAsync(a => a.Id == id && a.CourseId == courseId, ct);

    public void AddAnnouncement(LmsAnnouncement announcement) => Announcements.Add(announcement);

    public void RemoveAnnouncement(LmsAnnouncement announcement) => Announcements.Remove(announcement);
}
