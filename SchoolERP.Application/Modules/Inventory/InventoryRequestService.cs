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
/// Staff requests for store items (the Node app's requests.service.js): anyone on the teaching staff asks, only an admin decides,
/// and approving issues the stock through the normal stock-out rules.
/// </summary>
public sealed class InventoryRequestService(
    IInventoryRepository inventory, IInventoryService stock, IUnitOfWork unitOfWork, ICurrentUser user) : IInventoryRequestService
{
    private const int Limit = 300;

    private bool IsAdmin => user.Role == "admin";

    public async Task<List<InventoryRequestResponseDto>> ListAsync(string? status, CancellationToken ct = default) =>
        (await inventory.RequestsAsync(IsAdmin ? null : user.Id, string.IsNullOrEmpty(status) ? null : status, Limit, ct)).Select(r =>
            new InventoryRequestResponseDto(
                r.Id, r.ItemId, r.InventoryItem!.Name, r.InventoryItem.Unit, r.InventoryItem.Quantity, r.Quantity, r.ApprovedQuantity, r.Reason,
                r.Status, r.RequestedBy, r.RequestedByName, r.DecidedByName, r.DecidedOn, r.Remarks, r.CreatedAt)).ToList();

    /// <summary>What a requester may ask for: item names, units and stock, but not costs or suppliers.</summary>
    public async Task<List<InventoryCatalogItemDto>> CatalogAsync(CancellationToken ct = default) =>
        (await inventory.ItemsAsync(ct)).Select(i => new InventoryCatalogItemDto(i.Id, i.Name, i.Unit, i.Quantity)).ToList();

    public async Task<int> CreateAsync(InventoryRequestCreateDto request, CancellationToken ct = default)
    {
        if (!InventoryService.PositiveInt(request.Quantity)) throw HttpException.BadRequest("Quantity must be a whole number greater than zero");
        var reason = (request.Reason ?? "").Trim();
        if (reason == "") throw HttpException.BadRequest("Say what the items are needed for");
        if (request.ItemId is not { } itemId || await inventory.FindItemAsync(itemId, ct) is null) throw HttpException.NotFound("Item not found");

        var row = new InventoryRequest
        {
            ItemId = itemId,
            Quantity = (int)request.Quantity!.Value,
            Reason = reason,
            RequestedBy = user.Id,
            RequestedByName = user.Name ?? "",
        };
        inventory.AddRequest(row);
        await unitOfWork.SaveChangesAsync(ct);
        return row.Id;
    }

    /// <summary>Only the requester (or an admin) can withdraw, and only while it is undecided.</summary>
    public async Task CancelAsync(int id, CancellationToken ct = default)
    {
        await unitOfWork.InTransactionAsync(async () =>
        {
            var request = await inventory.LockRequestAsync(id, ct);
            if (request is null || (!IsAdmin && request.RequestedBy != user.Id)) throw HttpException.NotFound("Request not found");
            if (request.Status != "pending") throw HttpException.Conflict($"This request is already {request.Status}");
            request.Status = "cancelled";
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    /// <summary>
    /// Approving issues the stock through the normal stock-out rules (the item is locked, and you cannot issue more than is in
    /// stock). If stock is short nothing changes and the request stays pending. An admin may approve fewer than were asked for.
    /// </summary>
    public async Task ApproveAsync(int id, InventoryRequestApproveDto body, CancellationToken ct = default)
    {
        await unitOfWork.InTransactionAsync(async () =>
        {
            var request = await inventory.LockRequestAsync(id, ct) ?? throw HttpException.NotFound("Request not found");
            if (request.Status != "pending") throw HttpException.Conflict($"This request is already {request.Status}");
            var approved = body.Quantity ?? request.Quantity;
            if (!InventoryService.PositiveInt(approved) || approved > request.Quantity)
                throw HttpException.BadRequest($"Approved quantity must be between 1 and {request.Quantity}");

            var note = $"Request #{request.Id}: {request.Reason}";
            var movement = await stock.RecordMovementAsync(
                new StockMovementRequestDto(request.ItemId, "out", approved, null, null, request.RequestedByName, note.Length > 255 ? note[..255] : note, null),
                user.Name, null, ct);
            request.Status = "approved";
            request.ApprovedQuantity = (int)approved;
            request.DecidedByName = user.Name;
            request.DecidedOn = Clock.Today();
            request.MovementId = movement.Id;
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task RejectAsync(int id, InventoryRequestRejectDto body, CancellationToken ct = default)
    {
        var remarks = (body.Remarks ?? "").Trim();
        if (remarks == "") throw HttpException.BadRequest("Give a reason for rejecting");
        await unitOfWork.InTransactionAsync(async () =>
        {
            var request = await inventory.LockRequestAsync(id, ct) ?? throw HttpException.NotFound("Request not found");
            if (request.Status != "pending") throw HttpException.Conflict($"This request is already {request.Status}");
            request.Status = "rejected";
            request.Remarks = remarks;
            request.DecidedByName = user.Name;
            request.DecidedOn = Clock.Today();
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }
}
