namespace SchoolERP.Contracts.DTOs.Inventory;

/// <summary>A staff request for store items: { itemId, quantity, reason }.</summary>
public sealed record InventoryRequestCreateDto(int? ItemId, double? Quantity, string? Reason);

/// <summary>Approving: { quantity? } (fewer than were asked for; blank = all of it).</summary>
public sealed record InventoryRequestApproveDto(double? Quantity);

/// <summary>Rejecting: { remarks }.</summary>
public sealed record InventoryRequestRejectDto(string? Remarks);

/// <summary>A request with the item and its current stock.</summary>
public sealed record InventoryRequestResponseDto(
    int Id, int ItemId, string ItemName, string Unit, int InStock, int Quantity, int? ApprovedQuantity, string Reason, string Status,
    int RequestedBy, string RequestedByName, string? DecidedByName, DateOnly? DecidedOn, string? Remarks, DateTime CreatedAt);

/// <summary>What a requester may ask for: names, units and stock, never costs or suppliers.</summary>
public sealed record InventoryCatalogItemDto(int Id, string Name, string Unit, int InStock);
