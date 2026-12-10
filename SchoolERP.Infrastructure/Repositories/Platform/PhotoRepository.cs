using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

/// <summary>Photos and signatures of students, staff, applications and the school logo: the image bytes are kept in photos.data.</summary>
public sealed class PhotoRepository(ApplicationDbContext db) : Repository<Photo>(db), IPhotoRepository
{
    public Task<Photo?> GetAsync(string entity, int entityId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(p => p.Entity == entity && p.EntityId == entityId, ct);

    public Task<List<int>> EntityIdsWithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Read.Where(p => p.Entity == entity && ids.Contains(p.EntityId)).Select(p => p.EntityId).Distinct().ToListAsync(ct);

    public Task<List<Photo>> ListTrackedAsync(string entity, int entityId, CancellationToken ct = default) =>
        Set.Where(p => p.Entity == entity && p.EntityId == entityId).ToListAsync(ct);

    public Task<bool> OwnerExistsAsync(string ownerTable, int id, CancellationToken ct = default) => ownerTable switch
    {
        "student" => Db.Set<Student>().AnyAsync(s => s.Id == id, ct),
        "staff" => Db.Set<Staff>().AnyAsync(s => s.Id == id, ct),
        "admission" => Db.Set<Admission>().AnyAsync(a => a.Id == id, ct),
        _ => Task.FromResult(false),
    };
}
