using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Inventory;
using SchoolERP.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace SchoolERP.API.Controllers;

// The master tables of /api/inventory (inventory.routes.js crudRouter), mounted behind requireRole('admin').

/// <summary>/api/inventory/categories: name; the list adds itemCount; a category still in use cannot be deleted.</summary>
[Route("api/inventory/categories")]
[RequireRole("admin")]
public sealed class InventoryCategoriesController(ICrudService<InventoryCategory> crud, IInventoryService inventory)
    : CrudController<InventoryCategory, InventoryCategoryRequestDto>(crud)
{
    protected override string[] Fields => ["name"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await inventory.CategoriesAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => inventory.DeleteCategoryAsync(id, ct);
}

/// <summary>/api/inventory/items: name, categoryId, unit, reorderLevel (quantity changes only through movements); the list adds categoryName and lowStock.</summary>
[Route("api/inventory/items")]
[RequireRole("admin")]
public sealed class InventoryItemsController(ICrudService<InventoryItem> crud, IInventoryService inventory)
    : CrudController<InventoryItem, InventoryItemRequestDto>(crud)
{
    protected override string[] Fields => ["name", "categoryId", "unit", "reorderLevel"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await inventory.ItemsAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => inventory.DeleteItemAsync(id, ct);
}

/// <summary>/api/inventory/suppliers: name, contactPerson, phone, email, address; a supplier with orders cannot be deleted.</summary>
[Route("api/inventory/suppliers")]
[RequireRole("admin")]
public sealed class InventorySuppliersController(ICrudService<Supplier> crud, IInventoryService inventory)
    : CrudController<Supplier, SupplierRequestDto>(crud)
{
    protected override string[] Fields => ["name", "contactPerson", "phone", "email", "address"];
    protected override Task DeleteAsync(int id, CancellationToken ct) => inventory.DeleteSupplierAsync(id, ct);
}

/// <summary>/api/inventory/assets: the asset register; the list adds categoryName; an asset with maintenance history cannot be deleted.</summary>
[Route("api/inventory/assets")]
[RequireRole("admin")]
public sealed class InventoryAssetsController(ICrudService<Asset> crud, IInventoryService inventory)
    : CrudController<Asset, AssetRequestDto>(crud)
{
    protected override string[] Fields => ["assetTag", "name", "categoryId", "location", "purchaseDate", "cost", "status", "notes"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await inventory.AssetsAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => inventory.DeleteAssetAsync(id, ct);
}

/// <summary>/api/inventory/asset-maintenance: service records, latest first; the list adds assetTag and assetName.</summary>
[Route("api/inventory/asset-maintenance")]
[RequireRole("admin")]
public sealed class InventoryAssetMaintenanceController(ICrudService<AssetMaintenance> crud, IInventoryService inventory)
    : CrudController<AssetMaintenance, AssetMaintenanceRequestDto>(crud)
{
    protected override string[] Fields => ["assetId", "serviceDate", "description", "cost", "nextDue"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await inventory.AssetMaintenanceAsync(ct);
}
