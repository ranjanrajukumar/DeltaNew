using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Inventory;

namespace SchoolERP.API.Controllers;

/// <summary>/api/inventory: stock movements, purchase orders, the stock report and the asset summary (inventory.routes.js; admin).</summary>
[ApiController]
[Route("api/inventory")]
[RequireRole("admin")]
public sealed class InventoryController(IInventoryService inventory, ICurrentUser user) : ControllerBase
{
    // ---- stock movements

    /// <summary>?type=in|out&amp;itemId= : newest first, at most 300.</summary>
    [HttpGet("movements")]
    public async Task<IActionResult> Movements([FromQuery] string? type, [FromQuery] string? itemId, CancellationToken ct) =>
        Ok(await inventory.MovementsAsync(type, itemId, ct));

    /// <summary>{ itemId, type: in|out, quantity, unitCost?, supplierId?, party?, note?, date? }</summary>
    [HttpPost("movements")]
    public async Task<IActionResult> RecordMovement(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StockMovementRequestDto? request, CancellationToken ct)
    {
        var movement = await inventory.RecordMovementAsync(request.OrEmpty(), user.Name, null, ct);
        return StatusCode(201, new { id = movement.Id });
    }

    // ---- purchase orders

    /// <summary>?status=ordered|received|cancelled</summary>
    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] string? status, CancellationToken ct) => Ok(await inventory.OrdersAsync(status, ct));

    /// <summary>{ supplierId, orderDate?, expectedDate?, note?, lines: [{ itemId, quantity, unitCost }] }</summary>
    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PurchaseOrderRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await inventory.CreateOrderAsync(request.OrEmpty(), ct) });

    [HttpPost("orders/{id:int}/receive")]
    public async Task<IActionResult> ReceiveOrder(int id, CancellationToken ct)
    {
        await inventory.ReceiveOrderAsync(id, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("orders/{id:int}/cancel")]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken ct)
    {
        await inventory.CancelOrderAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- reports

    [HttpGet("assets/summary")]
    public async Task<IActionResult> AssetSummary(CancellationToken ct) => Ok(await inventory.AssetSummaryAsync(ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await inventory.SummaryAsync(ct));
}
