using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsMaterialRepository(ApplicationDbContext db) : Repository<LmsMaterial>(db), ILmsMaterialRepository
{
    public Task<List<LmsMaterial>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default) =>
        Read.Where(m => m.CourseId == courseId && (!publishedOnly || m.Published))
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).ToListAsync(ct);

    public Task<LmsMaterial?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(m => m.Id == id && m.CourseId == courseId, ct);

    public Task<LmsMaterial?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(m => m.Id == id && m.CourseId == courseId, ct);

    public Task<LmsMaterial?> LearnerFileAsync(int id, int? classId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(m => m.Id == id && m.Published && m.Kind == "file"
            && m.LmsCourse != null && m.LmsCourse.ClassId == classId && m.LmsCourse.Published, ct);

    public Task<List<LmsMaterial>> WithFilesOfCourseAsync(int courseId, CancellationToken ct = default) =>
        Set.Where(m => m.CourseId == courseId && m.AttachmentKey != null).ToListAsync(ct);
}
