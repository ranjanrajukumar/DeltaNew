using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Inventory;

/// <summary>A category with how many items use it.</summary>
public sealed record InventoryCategoryResponseDto(int Id, string Name, int ItemCount);

/// <summary>A stock item row plus its category name and whether it is at or below its reorder level.</summary>
public sealed record InventoryItemResponseDto(
    int Id, string Name, int? CategoryId, string Unit, int ReorderLevel, int Quantity, string? CategoryName, bool LowStock) : AuditedRowDto;

/// <summary>A stock item in the stock report: the item plus its stock value at the latest purchase cost.</summary>
public sealed record InventoryStockRowDto(
    int Id, string Name, int? CategoryId, string Unit, int ReorderLevel, int Quantity, string? CategoryName, bool LowStock, decimal Value) : AuditedRowDto;

/// <summary>Stock in or out of the store.</summary>
public sealed record StockMovementResponseDto(
    int Id, string Type, int Quantity, decimal? UnitCost, string? Party, string? Note, DateOnly Date, int? OrderId, string? CreatedByName,
    int ItemId, string ItemName, string Unit, string? SupplierName);

/// <summary>A purchase order with its supplier, lines and total.</summary>
public sealed record PurchaseOrderResponseDto(
    int Id, int SupplierId, string SupplierName, DateOnly OrderDate, DateOnly? ExpectedDate, string Status, DateOnly? ReceivedOn, string? Note,
    string? CreatedByName, decimal Total, List<PurchaseOrderLineResponseDto> Lines);

/// <summary>One line of a purchase order.</summary>
public sealed record PurchaseOrderLineResponseDto(int Id, int ItemId, string ItemName, string Unit, int Quantity, decimal UnitCost, decimal LineTotal);

/// <summary>The stock report: totals, low stock, open orders, this month's movements and every item with its value.</summary>
public sealed record InventorySummaryDto(
    int ItemCount, decimal TotalValue, List<InventoryStockRowDto> LowStock, int OpenOrders, InventoryMonthDto ThisMonth, List<InventoryStockRowDto> Items);

/// <summary>Units received and issued this month.</summary>
public sealed record InventoryMonthDto(int Received, int Issued);

/// <summary>An asset row plus its category name.</summary>
public sealed record AssetResponseDto(
    int Id, string AssetTag, string Name, int? CategoryId, string? Location, DateOnly? PurchaseDate, decimal Cost, string Status, string? Notes,
    string? CategoryName) : AuditedRowDto;

/// <summary>A service record plus the asset's tag and name.</summary>
public sealed record AssetMaintenanceResponseDto(
    int Id, int AssetId, DateOnly ServiceDate, string Description, decimal Cost, DateOnly? NextDue, string AssetTag, string AssetName) : AuditedRowDto;

/// <summary>Asset register totals and the services due within 30 days or overdue.</summary>
public sealed record AssetSummaryDto(
    int Total, int InUse, int InStore, int UnderRepair, int Disposed, decimal Value, List<AssetMaintenanceDueDto> MaintenanceDue);

/// <summary>An asset's latest service that falls due soon.</summary>
public sealed record AssetMaintenanceDueDto(int Id, string AssetTag, string Name, DateOnly? NextDue);
