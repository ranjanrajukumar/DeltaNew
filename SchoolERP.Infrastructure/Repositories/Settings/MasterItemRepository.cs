using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class MasterItemRepository(ApplicationDbContext db) : Repository<MasterItem>(db), IMasterItemRepository
{
    public Task<List<MasterItem>> ListAsync(int? typeId, CancellationToken ct = default) =>
        Read.Where(m => typeId == null || m.TypeId == typeId)
            .OrderBy(m => m.TypeId).ThenBy(m => m.SortOrder).ThenBy(m => m.Name)
            .ToListAsync(ct);

    public Task<int> CountOfTypeAsync(int typeId, CancellationToken ct = default) =>
        Set.IgnoreQueryFilters().CountAsync(m => m.TypeId == typeId, ct);

    public Task<bool> NameTakenAsync(int typeId, string name, CancellationToken ct = default) =>
        Set.AnyAsync(m => m.TypeId == typeId && m.Name == name, ct);

    public async Task<int> MaxSortOrderAsync(int typeId, CancellationToken ct = default) =>
        await Set.Where(m => m.TypeId == typeId).MaxAsync(m => (int?)m.SortOrder, ct) ?? 0;
}

public sealed class MasterTypeRepository(ApplicationDbContext db) : Repository<MasterType>(db), IMasterTypeRepository
{
    public Task<List<MasterType>> ListAsync(CancellationToken ct = default) =>
        Read.OrderBy(t => t.SortOrder).ThenBy(t => t.Label).ToListAsync(ct);

    public Task<MasterType?> FindByKeyAsync(string key, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(t => t.Key == key, ct);

    public Task<bool> KeyTakenAsync(string key, CancellationToken ct = default) =>
        Set.IgnoreQueryFilters().AnyAsync(t => t.Key == key, ct);

    public Task<bool> LabelTakenAsync(string label, int? exceptId, CancellationToken ct = default) =>
        Set.AnyAsync(t => t.Label == label && t.Id != exceptId, ct);

    public async Task<int> MaxSortOrderAsync(CancellationToken ct = default) =>
        await Set.MaxAsync(t => (int?)t.SortOrder, ct) ?? 0;
}
