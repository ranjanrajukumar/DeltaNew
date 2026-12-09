using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class DataToolsRepository(ApplicationDbContext db) : IDataToolsRepository
{
    public Task<List<T>> AllAsync<T>(CancellationToken ct = default) where T : class => db.Set<T>().AsNoTracking().ToListAsync(ct);

    public Task<int> CountAsync<T>(CancellationToken ct = default) where T : class => db.Set<T>().CountAsync(ct);

    public Task<List<string>> StudentAdmissionNosAsync(CancellationToken ct = default) =>
        db.Set<Student>().AsNoTracking().Select(s => s.AdmissionNo).ToListAsync(ct);

    public async Task<int> MaxStaffIdAsync(CancellationToken ct = default) =>
        await db.Set<Staff>().MaxAsync(s => (int?)s.Id, ct) ?? 0;

    public Task<List<string>> AllStaffNosAsync(CancellationToken ct = default) =>
        db.Set<Staff>().IgnoreQueryFilters().AsNoTracking().Select(s => s.StaffNo).ToListAsync(ct);

    public void Add<T>(T entity) where T : class => db.Set<T>().Add(entity);

    public void AddRange<T>(IEnumerable<T> entities) where T : class => db.Set<T>().AddRange(entities);
}
