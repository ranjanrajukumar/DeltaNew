using SchoolERP.Contracts.DTOs.Inventory;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>The school store (the Node app's inventory.service.js): items, suppliers, stock movements, purchase orders, assets.</summary>
public interface IInventoryService
{
    // ---- lists and deletes for the crud routes
    Task<List<InventoryCategoryResponseDto>> CategoriesAsync(CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);
    Task<List<InventoryItemResponseDto>> ItemsAsync(CancellationToken ct = default);
    Task DeleteItemAsync(int id, CancellationToken ct = default);
    Task DeleteSupplierAsync(int id, CancellationToken ct = default);
    Task<List<AssetResponseDto>> AssetsAsync(CancellationToken ct = default);
    Task DeleteAssetAsync(int id, CancellationToken ct = default);
    Task<List<AssetMaintenanceResponseDto>> AssetMaintenanceAsync(CancellationToken ct = default);

    // ---- stock movements
    /// <summary>
    /// Records stock in or out and updates the item's quantity in one transaction (joins an open one); the item row is locked
    /// so two issues at once cannot take more than is in stock. Returns the saved movement.
    /// </summary>
    Task<StockMovement> RecordMovementAsync(StockMovementRequestDto request, string? createdByName, int? orderId = null, CancellationToken ct = default);
    Task<List<StockMovementResponseDto>> MovementsAsync(string? type, string? itemId, CancellationToken ct = default);

    // ---- purchase orders
    Task<List<PurchaseOrderResponseDto>> OrdersAsync(string? status, CancellationToken ct = default);
    Task<int> CreateOrderAsync(PurchaseOrderRequestDto request, CancellationToken ct = default);
    /// <summary>Adds every line to stock; an order can be received only once.</summary>
    Task ReceiveOrderAsync(int id, CancellationToken ct = default);
    Task CancelOrderAsync(int id, CancellationToken ct = default);

    // ---- reports
    Task<InventorySummaryDto> SummaryAsync(CancellationToken ct = default);
    Task<AssetSummaryDto> AssetSummaryAsync(CancellationToken ct = default);
}
