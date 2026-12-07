using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class ParentRepository(ApplicationDbContext db) : Repository<Parent>(db), IParentRepository
{
    private DbSet<ParentStudent> Links => Db.Set<ParentStudent>();

    public async Task<List<Parent>> ListWithChildrenAsync(CancellationToken ct = default)
    {
        var parents = await Read.Include(p => p.User)
            .Include(p => p.ParentStudents.Where(l => l.Student != null)).ThenInclude(l => l.Student!).ThenInclude(s => s.SchoolClass)
            .Where(p => p.User != null)
            .OrderBy(p => p.Name).AsSplitQuery().ToListAsync(ct);
        return parents;
    }

    public Task<Parent?> ForUserAsync(int userId, CancellationToken ct = default) => Read.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<List<ParentStudent>> LinksAsync(int parentId, CancellationToken ct = default) =>
        Links.AsNoTracking().Where(l => l.ParentId == parentId).ToListAsync(ct);

    public Task<ParentStudent?> FindLinkAsync(int parentId, int studentId, CancellationToken ct = default) =>
        Links.FirstOrDefaultAsync(l => l.ParentId == parentId && l.StudentId == studentId, ct);

    public void AddLink(ParentStudent link) => Links.Add(link);

    public void RemoveLink(ParentStudent link) => Links.Remove(link);
}
