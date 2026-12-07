using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class FeeGroupRepository(ApplicationDbContext db) : Repository<FeeGroup>(db), IFeeGroupRepository
{
    public Task<List<FeeGroup>> ListWithItemsAsync(CancellationToken ct = default) =>
        Read.Include(g => g.FeeGroupItems.OrderBy(i => i.Id)).OrderBy(g => g.Name).ToListAsync(ct);

    public Task<FeeGroup?> WithItemsAsync(int id, CancellationToken ct = default) =>
        Read.Include(g => g.FeeGroupItems.OrderBy(i => i.Id)).FirstOrDefaultAsync(g => g.Id == id, ct);

    public Task<bool> ItemTitleExistsAsync(int groupId, string title, CancellationToken ct = default) =>
        Db.Set<FeeGroupItem>().AnyAsync(i => i.GroupId == groupId && i.Title == title, ct);

    public Task<FeeGroupItem?> FindItemAsync(int groupId, int itemId, CancellationToken ct = default) =>
        Db.Set<FeeGroupItem>().FirstOrDefaultAsync(i => i.Id == itemId && i.GroupId == groupId, ct);

    public void AddItem(FeeGroupItem item) => Db.Set<FeeGroupItem>().Add(item);

    public void RemoveItem(FeeGroupItem item) => Db.Set<FeeGroupItem>().Remove(item);
}
