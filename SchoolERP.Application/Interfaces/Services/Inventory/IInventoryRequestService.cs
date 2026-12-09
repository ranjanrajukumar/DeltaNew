using SchoolERP.Contracts.DTOs.Inventory;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Staff requests for store items (the Node app's requests.service.js): teachers ask, an admin approves or rejects.</summary>
public interface IInventoryRequestService
{
    /// <summary>Admins see every request; anyone else only their own.</summary>
    Task<List<InventoryRequestResponseDto>> ListAsync(string? status, CancellationToken ct = default);
    Task<List<InventoryCatalogItemDto>> CatalogAsync(CancellationToken ct = default);
    Task<int> CreateAsync(InventoryRequestCreateDto request, CancellationToken ct = default);
    Task CancelAsync(int id, CancellationToken ct = default);
    /// <summary>Issues the stock (fewer than asked for if quantity is given); if stock is short nothing changes.</summary>
    Task ApproveAsync(int id, InventoryRequestApproveDto request, CancellationToken ct = default);
    Task RejectAsync(int id, InventoryRequestRejectDto request, CancellationToken ct = default);
}
