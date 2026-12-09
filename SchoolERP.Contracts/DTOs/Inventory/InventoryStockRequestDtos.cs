namespace SchoolERP.Contracts.DTOs.Inventory;

/// <summary>{ itemId, type: in|out, quantity, unitCost?, supplierId?, party?, note?, date? }</summary>
public sealed record StockMovementRequestDto(
    int? ItemId, string? Type, double? Quantity, decimal? UnitCost, int? SupplierId, string? Party, string? Note, DateOnly? Date);

/// <summary>{ supplierId, orderDate?, expectedDate?, note?, lines: [{ itemId, quantity, unitCost }] }</summary>
public sealed record PurchaseOrderRequestDto(
    int? SupplierId, DateOnly? OrderDate, DateOnly? ExpectedDate, string? Note, List<PurchaseOrderLineRequestDto?>? Lines);

/// <summary>One item on a new purchase order.</summary>
public sealed record PurchaseOrderLineRequestDto(int? ItemId, double? Quantity, decimal? UnitCost);
