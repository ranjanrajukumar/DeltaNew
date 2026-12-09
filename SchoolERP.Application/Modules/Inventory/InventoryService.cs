using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Inventory;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Inventory;

/// <summary>
/// The school store (the Node app's inventory.service.js): categories, items and suppliers, stock in and out, purchase orders,
/// the stock report, and the asset register with its maintenance.
/// </summary>
public sealed class InventoryService(IInventoryRepository inventory, IUnitOfWork unitOfWork, ICurrentUser user) : IInventoryService
{
    private const int MovementLimit = 300;
    private const int MaintenanceHorizonDays = 30;

    /// <summary>Number.isInteger(Number(value)) && Number(value) > 0</summary>
    internal static bool PositiveInt(double? value) => value is { } d && d == Math.Floor(d) && d > 0 && d <= int.MaxValue;

    /// <summary>fromCents(toCents(x)): money to two places, halves away from zero.</summary>
    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    // ---------------------------------------------------------------- categories, items, suppliers

    public async Task<List<InventoryCategoryResponseDto>> CategoriesAsync(CancellationToken ct = default) =>
        (await inventory.CategoriesWithItemsAsync(ct)).Select(c => new InventoryCategoryResponseDto(c.Id, c.Name, c.InventoryItems.Count)).ToList();

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var category = await inventory.FindCategoryAsync(id, ct) ?? throw HttpException.NotFound("Category not found");
        if (await inventory.CategoryInUseAsync(id, ct)) throw HttpException.Conflict("Items or assets still use this category");
        inventory.RemoveCategory(category);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static InventoryItemResponseDto ItemRow(InventoryItem i) =>
        new InventoryItemResponseDto(i.Id, i.Name, i.CategoryId, i.Unit, i.ReorderLevel, i.Quantity, i.InventoryCategory?.Name, i.Quantity <= i.ReorderLevel)
            .WithAudit(i);

    public async Task<List<InventoryItemResponseDto>> ItemsAsync(CancellationToken ct = default) =>
        (await inventory.ItemsAsync(ct)).Select(ItemRow).ToList();

    /// <summary>An item with stock history cannot be deleted: the movements are the record of where stock went.</summary>
    public async Task DeleteItemAsync(int id, CancellationToken ct = default)
    {
        var item = await inventory.FindItemAsync(id, ct) ?? throw HttpException.NotFound("Item not found");
        if (await inventory.ItemHasHistoryAsync(id, ct))
            throw HttpException.Conflict("This item has stock or order history and cannot be deleted");
        inventory.RemoveItem(item);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteSupplierAsync(int id, CancellationToken ct = default)
    {
        var supplier = await inventory.FindSupplierAsync(id, ct) ?? throw HttpException.NotFound("Supplier not found");
        if (await inventory.SupplierHasOrdersAsync(id, ct))
            throw HttpException.Conflict("This supplier has purchase orders and cannot be deleted");
        inventory.RemoveSupplier(supplier);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- stock movements

    public async Task<StockMovement> RecordMovementAsync(
        StockMovementRequestDto request, string? createdByName, int? orderId = null, CancellationToken ct = default)
    {
        if (request.Type is not ("in" or "out")) throw HttpException.BadRequest("Type must be in or out");
        if (!PositiveInt(request.Quantity)) throw HttpException.BadRequest("Quantity must be a whole number greater than zero");
        if (request.UnitCost is < 0) throw HttpException.BadRequest("Unit cost is invalid");
        var quantity = (int)request.Quantity!.Value;
        var supplierId = request.SupplierId is { } s && s != 0 ? s : (int?)null;

        return await unitOfWork.InTransactionAsync(async () =>
        {
            var item = (request.ItemId is { } itemId ? await inventory.LockItemAsync(itemId, ct) : null)
                ?? throw HttpException.NotFound("Item not found");
            if (supplierId is { } sid && !await inventory.SupplierExistsAsync(sid, ct)) throw HttpException.NotFound("Supplier not found");

            var delta = request.Type == "in" ? quantity : -quantity;
            if (item.Quantity + delta < 0) throw HttpException.Conflict($"Only {item.Quantity} {item.Unit} of {item.Name} in stock");

            item.Quantity += delta;
            var movement = new StockMovement
            {
                ItemId = item.Id,
                Type = request.Type,
                Quantity = quantity,
                UnitCost = request.UnitCost,
                SupplierId = supplierId,
                OrderId = orderId is { } o && o != 0 ? o : null,
                Party = string.IsNullOrEmpty(request.Party) ? null : request.Party,
                Note = string.IsNullOrEmpty(request.Note) ? null : request.Note,
                Date = request.Date ?? Clock.Today(),
                CreatedByName = createdByName,
            };
            inventory.AddMovement(movement);
            await unitOfWork.SaveChangesAsync(ct);
            return movement;
        }, ct);
    }

    public async Task<List<StockMovementResponseDto>> MovementsAsync(string? type, string? itemId, CancellationToken ct = default)
    {
        int? item = string.IsNullOrEmpty(itemId) ? null : int.TryParse(itemId.Trim(), out var n) ? n : -1;
        return (await inventory.MovementsAsync(string.IsNullOrEmpty(type) ? null : type, item, MovementLimit, ct)).Select(m => new StockMovementResponseDto(
            m.Id, m.Type, m.Quantity, m.UnitCost, m.Party, m.Note, m.Date, m.OrderId, m.CreatedByName,
            m.ItemId, m.InventoryItem!.Name, m.InventoryItem.Unit, m.Supplier?.Name)).ToList();
    }

    // ---------------------------------------------------------------- purchase orders

    private static PurchaseOrderResponseDto OrderRow(PurchaseOrder o)
    {
        var lines = o.PurchaseOrderLines.Where(l => l.InventoryItem != null).OrderBy(l => l.Id).Select(l => new PurchaseOrderLineResponseDto(
            l.Id, l.ItemId, l.InventoryItem!.Name, l.InventoryItem.Unit, l.Quantity, l.UnitCost, Money(l.Quantity * Money(l.UnitCost)))).ToList();
        return new PurchaseOrderResponseDto(
            o.Id, o.SupplierId, o.Supplier!.Name, o.OrderDate, o.ExpectedDate, o.Status, o.ReceivedOn, o.Note, o.CreatedByName,
            Money(lines.Sum(l => l.LineTotal)), lines);
    }

    public async Task<List<PurchaseOrderResponseDto>> OrdersAsync(string? status, CancellationToken ct = default) =>
        (await inventory.OrdersAsync(string.IsNullOrEmpty(status) ? null : status, ct)).Select(OrderRow).ToList();

    public async Task<int> CreateOrderAsync(PurchaseOrderRequestDto request, CancellationToken ct = default)
    {
        if (request.SupplierId is not { } supplierId || supplierId == 0 || !await inventory.SupplierExistsAsync(supplierId, ct))
            throw HttpException.NotFound("Supplier not found");
        var lines = request.Lines ?? [];
        if (lines.Count == 0) throw HttpException.BadRequest("Add at least one item to the order");
        var itemIds = lines.Select(l => l?.ItemId ?? 0).ToList();
        if (itemIds.Distinct().Count() != itemIds.Count) throw HttpException.BadRequest("Each item can appear only once in an order");
        if (lines.Any(l => l is null || !PositiveInt(l.Quantity) || (l.UnitCost ?? 0) < 0))
            throw HttpException.BadRequest("Every line needs a whole quantity above zero and a valid cost");
        if (await inventory.CountItemsAsync(itemIds, ct) != itemIds.Count) throw HttpException.NotFound("One of the items does not exist");

        var order = new PurchaseOrder
        {
            SupplierId = supplierId,
            OrderDate = request.OrderDate ?? Clock.Today(),
            ExpectedDate = request.ExpectedDate,
            Note = string.IsNullOrEmpty(request.Note) ? null : request.Note,
            CreatedByName = user.Name,
            PurchaseOrderLines = lines.Select(l => new PurchaseOrderLine
            {
                ItemId = l!.ItemId!.Value,
                Quantity = (int)l.Quantity!.Value,
                UnitCost = l.UnitCost ?? 0,
            }).ToList(),
        };
        inventory.AddOrder(order);
        await unitOfWork.SaveChangesAsync(ct);
        return order.Id;
    }

    /// <summary>Receiving adds every line to stock. The order is locked first, so it can be received only once.</summary>
    public async Task ReceiveOrderAsync(int id, CancellationToken ct = default)
    {
        await unitOfWork.InTransactionAsync(async () =>
        {
            var order = await inventory.LockOrderAsync(id, ct) ?? throw HttpException.NotFound("Order not found");
            if (order.Status != "ordered") throw HttpException.Conflict($"This order is already {order.Status}");
            foreach (var line in await inventory.OrderLinesAsync(id, ct))
            {
                await RecordMovementAsync(
                    new StockMovementRequestDto(line.ItemId, "in", line.Quantity, line.UnitCost, order.SupplierId, null, $"Purchase order #{order.Id}", null),
                    user.Name, order.Id, ct);
            }
            order.Status = "received";
            order.ReceivedOn = Clock.Today();
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task CancelOrderAsync(int id, CancellationToken ct = default)
    {
        await unitOfWork.InTransactionAsync(async () =>
        {
            var order = await inventory.LockOrderAsync(id, ct) ?? throw HttpException.NotFound("Order not found");
            if (order.Status != "ordered") throw HttpException.Conflict($"This order is already {order.Status}");
            order.Status = "cancelled";
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    // ---------------------------------------------------------------- reports

    /// <summary>Stock value uses each item's most recent purchase cost; items never bought with a cost count as zero.</summary>
    public async Task<InventorySummaryDto> SummaryAsync(CancellationToken ct = default)
    {
        var items = await inventory.ItemsAsync(ct);
        var cost = new Dictionary<int, decimal>();
        foreach (var m in await inventory.CostedInMovementsAsync(ct)) cost[m.ItemId] = Money(m.UnitCost!.Value); // later rows overwrite earlier ones
        var today = Clock.Today();
        var month = await inventory.MovementsSinceAsync(new DateOnly(today.Year, today.Month, 1), ct);

        var rows = items.Select(i => new InventoryStockRowDto(
            i.Id, i.Name, i.CategoryId, i.Unit, i.ReorderLevel, i.Quantity, i.InventoryCategory?.Name, i.Quantity <= i.ReorderLevel,
            Money(i.Quantity * cost.GetValueOrDefault(i.Id))).WithAudit(i)).ToList();
        int Sum(string type) => month.Where(m => m.Type == type).Sum(m => m.Quantity);

        return new InventorySummaryDto(
            items.Count,
            Money(rows.Sum(r => r.Value)),
            rows.Where(r => r.LowStock).ToList(),
            await inventory.OpenOrderCountAsync(ct),
            new InventoryMonthDto(Sum("in"), Sum("out")),
            rows);
    }

    // ---------------------------------------------------------------- assets and their maintenance

    public async Task<List<AssetResponseDto>> AssetsAsync(CancellationToken ct = default) =>
        (await inventory.AssetsAsync(ct)).Select(a => new AssetResponseDto(
            a.Id, a.AssetTag, a.Name, a.CategoryId, a.Location, a.PurchaseDate, a.Cost, a.Status, a.Notes, a.InventoryCategory?.Name).WithAudit(a)).ToList();

    public async Task<List<AssetMaintenanceResponseDto>> AssetMaintenanceAsync(CancellationToken ct = default) =>
        (await inventory.AssetMaintenanceAsync(ct)).Select(m => new AssetMaintenanceResponseDto(
            m.Id, m.AssetId, m.ServiceDate, m.Description, m.Cost, m.NextDue, m.Asset!.AssetTag, m.Asset.Name).WithAudit(m)).ToList();

    public async Task DeleteAssetAsync(int id, CancellationToken ct = default)
    {
        var asset = await inventory.FindAssetAsync(id, ct) ?? throw HttpException.NotFound("Asset not found");
        if (await inventory.AssetHasMaintenanceAsync(id, ct))
            throw HttpException.Conflict("This asset has maintenance history; mark it disposed instead of deleting it");
        inventory.RemoveAsset(asset);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Register totals and each asset's latest service that is due within 30 days or already overdue.</summary>
    public async Task<AssetSummaryDto> AssetSummaryAsync(CancellationToken ct = default)
    {
        var assets = await inventory.AssetsAsync(ct);
        var services = await inventory.ServicesWithNextDueAsync(ct);
        var live = assets.Where(a => a.Status != "disposed").ToList();
        var horizon = Clock.Today().AddDays(MaintenanceHorizonDays);
        var latest = services.GroupBy(m => m.AssetId).Select(g => g.First()); // services come latest first

        return new AssetSummaryDto(
            assets.Count,
            assets.Count(a => a.Status == "in_use"),
            assets.Count(a => a.Status == "in_store"),
            assets.Count(a => a.Status == "under_repair"),
            assets.Count - live.Count,
            Money(live.Sum(a => Money(a.Cost))),
            latest.Where(m => m.Asset!.Status != "disposed" && m.NextDue <= horizon)
                .OrderBy(m => m.NextDue)
                .Select(m => new AssetMaintenanceDueDto(m.Id, m.Asset!.AssetTag, m.Asset.Name, m.NextDue)).ToList());
    }
}
