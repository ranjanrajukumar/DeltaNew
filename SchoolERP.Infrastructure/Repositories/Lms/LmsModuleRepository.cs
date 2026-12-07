using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsModuleRepository(ApplicationDbContext db) : Repository<LmsModule>(db), ILmsModuleRepository
{
    public Task<List<LmsModule>> ListForCourseAsync(int courseId, CancellationToken ct = default) =>
        Read.Where(m => m.CourseId == courseId).OrderBy(m => m.Sequence).ThenBy(m => m.Id).ToListAsync(ct);

    public Task<LmsModule?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(m => m.Id == id && m.CourseId == courseId, ct);

    public Task<bool> ExistsInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.AnyAsync(m => m.Id == id && m.CourseId == courseId, ct);

    public Task<bool> PublishedInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.AnyAsync(m => m.Id == id && m.CourseId == courseId && m.Published, ct);

    public Task<List<int>> PublishedIdsAsync(int courseId, CancellationToken ct = default) =>
        Set.Where(m => m.CourseId == courseId && m.Published).Select(m => m.Id).ToListAsync(ct);
}
