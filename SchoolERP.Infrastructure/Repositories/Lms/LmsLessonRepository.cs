using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsLessonRepository(ApplicationDbContext db) : Repository<LmsLesson>(db), ILmsLessonRepository
{
    private DbSet<LmsLessonPart> Parts => Db.Set<LmsLessonPart>();
    private DbSet<LmsProgress> Progress => Db.Set<LmsProgress>();

    /// <summary>Every column but the legacy base64 attachment data, with the module.</summary>
    private static readonly Expression<Func<LmsLesson, LmsLesson>> WithoutData = l => new LmsLesson
    {
        Id = l.Id, CourseId = l.CourseId, ModuleId = l.ModuleId, Title = l.Title, Content = l.Content, VideoUrl = l.VideoUrl,
        ResourceUrl = l.ResourceUrl, AttachmentKey = l.AttachmentKey, AttachmentName = l.AttachmentName, AttachmentMime = l.AttachmentMime,
        AttachmentSize = l.AttachmentSize, Sequence = l.Sequence, Published = l.Published, CreatedAt = l.CreatedAt, UpdatedAt = l.UpdatedAt,
        LmsModule = l.LmsModule,
    };

    public Task<List<LmsLesson>> ListForCourseAsync(int courseId, CancellationToken ct = default) =>
        Read.Where(l => l.CourseId == courseId).OrderBy(l => l.Sequence).ThenBy(l => l.Id).Select(WithoutData).ToListAsync(ct);

    public Task<List<LmsLesson>> PublishedForLearnerAsync(int courseId, IReadOnlyCollection<int> publishedModuleIds, CancellationToken ct = default) =>
        Read.Where(l => l.CourseId == courseId && l.Published && (l.ModuleId == null || publishedModuleIds.Contains(l.ModuleId.Value)))
            .OrderBy(l => l.Sequence).ThenBy(l => l.Id).Select(WithoutData).ToListAsync(ct);

    public Task<LmsLesson?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(l => l.Id == id && l.CourseId == courseId, ct);

    public Task<LmsLesson?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(l => l.Id == id && l.CourseId == courseId, ct);

    public Task<LmsLesson?> GetHeaderAsync(int id, int courseId, CancellationToken ct = default) =>
        Read.Where(l => l.Id == id && l.CourseId == courseId).Select(WithoutData).FirstOrDefaultAsync(ct);

    public Task<LmsLesson?> LearnerLessonAsync(int id, int? classId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(l => l.Id == id && l.Published && l.LmsCourse != null && l.LmsCourse.ClassId == classId && l.LmsCourse.Published, ct);

    public Task<int> CountByModuleAsync(int moduleId, CancellationToken ct = default) => Set.CountAsync(l => l.ModuleId == moduleId, ct);

    public Task<List<int>> PublishedIdsAsync(int courseId, CancellationToken ct = default) =>
        Set.Where(l => l.CourseId == courseId && l.Published).Select(l => l.Id).ToListAsync(ct);

    public Task<List<LmsLesson>> WithFilesOfCourseAsync(int courseId, CancellationToken ct = default) =>
        Set.Where(l => l.CourseId == courseId && l.AttachmentKey != null).ToListAsync(ct);

    public Task<List<LmsLessonPart>> PartsAsync(int lessonId, CancellationToken ct = default) =>
        Parts.AsNoTracking().Where(p => p.LessonId == lessonId).OrderBy(p => p.Sequence).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<List<LmsLessonPart>> PublishedPartsAsync(IReadOnlyCollection<int> lessonIds, CancellationToken ct = default) =>
        Parts.AsNoTracking().Where(p => lessonIds.Contains(p.LessonId) && p.Published).OrderBy(p => p.Sequence).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<LmsLessonPart?> FindPartAsync(int id, int lessonId, CancellationToken ct = default) =>
        Parts.FirstOrDefaultAsync(p => p.Id == id && p.LessonId == lessonId, ct);

    public Task<LmsLessonPart?> GetPartAsync(int id, int lessonId, CancellationToken ct = default) =>
        Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.LessonId == lessonId, ct);

    public Task<LmsLessonPart?> LearnerFilePartAsync(int id, int? classId, CancellationToken ct = default) =>
        Parts.AsNoTracking().Include(p => p.LmsLesson)
            .FirstOrDefaultAsync(p => p.Id == id && p.Published && p.Kind == "file" && p.LmsLesson != null && p.LmsLesson.Published
                && p.LmsCourse != null && p.LmsCourse.ClassId == classId && p.LmsCourse.Published, ct);

    public Task<List<LmsLessonPart>> PartsWithFilesAsync(int? lessonId, int? courseId, CancellationToken ct = default) =>
        Parts.Where(p => p.AttachmentKey != null && (lessonId == null || p.LessonId == lessonId) && (courseId == null || p.CourseId == courseId))
            .ToListAsync(ct);

    public void AddPart(LmsLessonPart part) => Parts.Add(part);

    public void RemovePart(LmsLessonPart part) => Parts.Remove(part);

    public Task<List<LmsProgress>> ProgressAsync(IReadOnlyCollection<int> studentIds, IReadOnlyCollection<int> lessonIds, CancellationToken ct = default) =>
        Progress.AsNoTracking().Where(p => studentIds.Contains(p.StudentId) && lessonIds.Contains(p.LessonId)).ToListAsync(ct);

    public Task<LmsProgress?> FindProgressAsync(int studentId, int lessonId, CancellationToken ct = default) =>
        Progress.FirstOrDefaultAsync(p => p.StudentId == studentId && p.LessonId == lessonId, ct);

    public void AddProgress(LmsProgress progress) => Progress.Add(progress);
}
