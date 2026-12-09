using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class InventoryRepository(ApplicationDbContext db) : IInventoryRepository
{
    private DbSet<InventoryItem> Items => db.Set<InventoryItem>();
    private DbSet<StockMovement> Movements => db.Set<StockMovement>();
    private DbSet<PurchaseOrder> Orders => db.Set<PurchaseOrder>();

    // ---- categories, items, suppliers

    public Task<List<InventoryCategory>> CategoriesWithItemsAsync(CancellationToken ct = default) =>
        db.Set<InventoryCategory>().AsNoTracking().Include(c => c.InventoryItems).OrderBy(c => c.Name).ToListAsync(ct);

    public Task<InventoryCategory?> FindCategoryAsync(int id, CancellationToken ct = default) =>
        db.Set<InventoryCategory>().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<bool> CategoryInUseAsync(int id, CancellationToken ct = default) =>
        await Items.AnyAsync(i => i.CategoryId == id, ct) || await db.Set<Asset>().AnyAsync(a => a.CategoryId == id, ct);

    public void RemoveCategory(InventoryCategory category) => db.Set<InventoryCategory>().Remove(category);

    public Task<List<InventoryItem>> ItemsAsync(CancellationToken ct = default) =>
        Items.AsNoTracking().Include(i => i.InventoryCategory).OrderBy(i => i.Name).ToListAsync(ct);

    public Task<InventoryItem?> FindItemAsync(int id, CancellationToken ct = default) => Items.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<bool> ItemHasHistoryAsync(int id, CancellationToken ct = default) =>
        await Movements.AnyAsync(m => m.ItemId == id, ct)
        || await db.Set<PurchaseOrderLine>().AnyAsync(l => l.ItemId == id, ct)
        || await db.Set<InventoryRequest>().AnyAsync(r => r.ItemId == id, ct);

    public void RemoveItem(InventoryItem item) => Items.Remove(item);

    public Task<InventoryItem?> LockItemAsync(int id, CancellationToken ct = default) =>
        Items.FromSql($"SELECT * FROM inventory_items WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<int> CountItemsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Items.CountAsync(i => ids.Contains(i.Id), ct);

    public Task<Supplier?> FindSupplierAsync(int id, CancellationToken ct = default) =>
        db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<bool> SupplierExistsAsync(int id, CancellationToken ct = default) => db.Set<Supplier>().AnyAsync(s => s.Id == id, ct);

    public Task<bool> SupplierHasOrdersAsync(int id, CancellationToken ct = default) => Orders.AnyAsync(o => o.SupplierId == id, ct);

    public void RemoveSupplier(Supplier supplier) => db.Set<Supplier>().Remove(supplier);

    // ---- stock movements

    public void AddMovement(StockMovement movement) => Movements.Add(movement);

    public Task<List<StockMovement>> MovementsAsync(string? type, int? itemId, int limit, CancellationToken ct = default) =>
        Movements.AsNoTracking().Include(m => m.InventoryItem).Include(m => m.Supplier)
            .Where(m => m.InventoryItem != null && (type == null || m.Type == type) && (itemId == null || m.ItemId == itemId))
            .OrderByDescending(m => m.Id).Take(limit).ToListAsync(ct);

    public Task<List<StockMovement>> CostedInMovementsAsync(CancellationToken ct = default) =>
        Movements.AsNoTracking().Where(m => m.Type == "in" && m.UnitCost != null).OrderBy(m => m.Id).ToListAsync(ct);

    public Task<List<StockMovement>> MovementsSinceAsync(DateOnly from, CancellationToken ct = default) =>
        Movements.AsNoTracking().Where(m => m.Date >= from).ToListAsync(ct);

    // ---- purchase orders

    public Task<List<PurchaseOrder>> OrdersAsync(string? status, CancellationToken ct = default) =>
        Orders.AsNoTracking().Include(o => o.Supplier).Include(o => o.PurchaseOrderLines).ThenInclude(l => l.InventoryItem)
            .Where(o => o.Supplier != null && (status == null || o.Status == status))
            .OrderByDescending(o => o.Id).AsSplitQuery().ToListAsync(ct);

    public void AddOrder(PurchaseOrder order) => Orders.Add(order);

    public Task<PurchaseOrder?> LockOrderAsync(int id, CancellationToken ct = default) =>
        Orders.FromSql($"SELECT * FROM purchase_orders WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<List<PurchaseOrderLine>> OrderLinesAsync(int orderId, CancellationToken ct = default) =>
        db.Set<PurchaseOrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).OrderBy(l => l.Id).ToListAsync(ct);

    public Task<int> OpenOrderCountAsync(CancellationToken ct = default) => Orders.CountAsync(o => o.Status == "ordered", ct);

    // ---- assets

    public Task<List<Asset>> AssetsAsync(CancellationToken ct = default) =>
        db.Set<Asset>().AsNoTracking().Include(a => a.InventoryCategory).OrderBy(a => a.AssetTag).ToListAsync(ct);

    public Task<Asset?> FindAssetAsync(int id, CancellationToken ct = default) => db.Set<Asset>().FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> AssetHasMaintenanceAsync(int id, CancellationToken ct = default) =>
        db.Set<AssetMaintenance>().AnyAsync(m => m.AssetId == id, ct);

    public void RemoveAsset(Asset asset) => db.Set<Asset>().Remove(asset);

    public Task<List<AssetMaintenance>> AssetMaintenanceAsync(CancellationToken ct = default) =>
        db.Set<AssetMaintenance>().AsNoTracking().Include(m => m.Asset).Where(m => m.Asset != null)
            .OrderByDescending(m => m.ServiceDate).ThenByDescending(m => m.Id).ToListAsync(ct);

    public Task<List<AssetMaintenance>> ServicesWithNextDueAsync(CancellationToken ct = default) =>
        db.Set<AssetMaintenance>().AsNoTracking().Include(m => m.Asset).Where(m => m.NextDue != null && m.Asset != null)
            .OrderByDescending(m => m.ServiceDate).ThenByDescending(m => m.Id).ToListAsync(ct);

    // ---- staff requests

    public Task<List<InventoryRequest>> RequestsAsync(int? requestedBy, string? status, int limit, CancellationToken ct = default) =>
        db.Set<InventoryRequest>().AsNoTracking().Include(r => r.InventoryItem)
            .Where(r => r.InventoryItem != null && (requestedBy == null || r.RequestedBy == requestedBy) && (status == null || r.Status == status))
            .OrderByDescending(r => r.Id).Take(limit).ToListAsync(ct);

    public Task<InventoryRequest?> FindRequestAsync(int id, CancellationToken ct = default) =>
        db.Set<InventoryRequest>().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<InventoryRequest?> LockRequestAsync(int id, CancellationToken ct = default) =>
        db.Set<InventoryRequest>().FromSql($"SELECT * FROM inventory_requests WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public void AddRequest(InventoryRequest request) => db.Set<InventoryRequest>().Add(request);
}
