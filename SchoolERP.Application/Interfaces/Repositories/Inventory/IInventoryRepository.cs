using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Store items, categories, suppliers, stock movements, purchase orders, assets and staff item requests (EF Core).</summary>
public interface IInventoryRepository
{
    // ---- categories, items, suppliers
    /// <summary>Categories by name with their items (read-only).</summary>
    Task<List<InventoryCategory>> CategoriesWithItemsAsync(CancellationToken ct = default);
    Task<InventoryCategory?> FindCategoryAsync(int id, CancellationToken ct = default);
    /// <summary>True when an item or an asset still uses the category.</summary>
    Task<bool> CategoryInUseAsync(int id, CancellationToken ct = default);
    void RemoveCategory(InventoryCategory category);

    /// <summary>Items by name with their category (read-only).</summary>
    Task<List<InventoryItem>> ItemsAsync(CancellationToken ct = default);
    Task<InventoryItem?> FindItemAsync(int id, CancellationToken ct = default);
    /// <summary>True when the item has stock movements, purchase order lines or requests.</summary>
    Task<bool> ItemHasHistoryAsync(int id, CancellationToken ct = default);
    void RemoveItem(InventoryItem item);
    /// <summary>The item, locked for update until the transaction ends.</summary>
    Task<InventoryItem?> LockItemAsync(int id, CancellationToken ct = default);
    /// <summary>How many of these ids are existing items.</summary>
    Task<int> CountItemsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<Supplier?> FindSupplierAsync(int id, CancellationToken ct = default);
    Task<bool> SupplierExistsAsync(int id, CancellationToken ct = default);
    Task<bool> SupplierHasOrdersAsync(int id, CancellationToken ct = default);
    void RemoveSupplier(Supplier supplier);

    // ---- stock movements
    void AddMovement(StockMovement movement);
    /// <summary>Newest first with item and supplier (read-only), at most <paramref name="limit"/>.</summary>
    Task<List<StockMovement>> MovementsAsync(string? type, int? itemId, int limit, CancellationToken ct = default);
    /// <summary>Stock-in movements with a cost, oldest first (read-only).</summary>
    Task<List<StockMovement>> CostedInMovementsAsync(CancellationToken ct = default);
    /// <summary>Movements dated on or after the day (read-only).</summary>
    Task<List<StockMovement>> MovementsSinceAsync(DateOnly from, CancellationToken ct = default);

    // ---- purchase orders
    /// <summary>Newest first with supplier and lines with their items (read-only).</summary>
    Task<List<PurchaseOrder>> OrdersAsync(string? status, CancellationToken ct = default);
    void AddOrder(PurchaseOrder order);
    /// <summary>The order, locked for update until the transaction ends.</summary>
    Task<PurchaseOrder?> LockOrderAsync(int id, CancellationToken ct = default);
    Task<List<PurchaseOrderLine>> OrderLinesAsync(int orderId, CancellationToken ct = default);
    Task<int> OpenOrderCountAsync(CancellationToken ct = default);

    // ---- assets
    /// <summary>Assets by tag with their category (read-only).</summary>
    Task<List<Asset>> AssetsAsync(CancellationToken ct = default);
    Task<Asset?> FindAssetAsync(int id, CancellationToken ct = default);
    Task<bool> AssetHasMaintenanceAsync(int id, CancellationToken ct = default);
    void RemoveAsset(Asset asset);
    /// <summary>Every service record, latest first, with its asset (read-only).</summary>
    Task<List<AssetMaintenance>> AssetMaintenanceAsync(CancellationToken ct = default);
    /// <summary>Service records with a next-due date, latest first, with their asset (read-only).</summary>
    Task<List<AssetMaintenance>> ServicesWithNextDueAsync(CancellationToken ct = default);

    // ---- staff requests
    /// <summary>Newest first with the item (read-only), at most <paramref name="limit"/>; requestedBy null = everyone's.</summary>
    Task<List<InventoryRequest>> RequestsAsync(int? requestedBy, string? status, int limit, CancellationToken ct = default);
    Task<InventoryRequest?> FindRequestAsync(int id, CancellationToken ct = default);
    /// <summary>The request, locked for update until the transaction ends.</summary>
    Task<InventoryRequest?> LockRequestAsync(int id, CancellationToken ct = default);
    void AddRequest(InventoryRequest request);
}
