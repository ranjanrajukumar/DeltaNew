namespace SchoolERP.Contracts.DTOs.Inventory;

/// <summary>An item category (create or partial update).</summary>
public sealed record InventoryCategoryRequestDto(string? Name);

/// <summary>A stock item (create or partial update). Quantity is not writable: stock changes only through movements.</summary>
public sealed record InventoryItemRequestDto(string? Name, int? CategoryId, string? Unit, int? ReorderLevel);

/// <summary>A supplier (create or partial update).</summary>
public sealed record SupplierRequestDto(string? Name, string? ContactPerson, string? Phone, string? Email, string? Address);

/// <summary>An asset in the register (create or partial update); status is in_use, in_store, under_repair or disposed.</summary>
public sealed record AssetRequestDto(
    string? AssetTag, string? Name, int? CategoryId, string? Location, DateOnly? PurchaseDate, decimal? Cost, string? Status, string? Notes);

/// <summary>A service record for an asset (create or partial update).</summary>
public sealed record AssetMaintenanceRequestDto(int? AssetId, DateOnly? ServiceDate, string? Description, decimal? Cost, DateOnly? NextDue);
