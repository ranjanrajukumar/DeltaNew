using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Inventory;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/inventory-requests (requests.routes.js): admins and teachers ask for store items and see their requests (admins see all);
/// only an admin approves or rejects.
/// </summary>
[ApiController]
[Route("api/inventory-requests")]
public sealed class InventoryRequestsController(IInventoryRequestService requests) : ControllerBase
{
    [HttpGet("catalog")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Catalog(CancellationToken ct) => Ok(await requests.CatalogAsync(ct));

    /// <summary>?status=pending|approved|rejected|cancelled</summary>
    [HttpGet]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> List([FromQuery] string? status, CancellationToken ct) => Ok(await requests.ListAsync(status, ct));

    /// <summary>{ itemId, quantity, reason }</summary>
    [HttpPost]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Create(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryRequestCreateDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await requests.CreateAsync(request.OrEmpty(), ct) });

    [HttpPost("{id:int}/cancel")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await requests.CancelAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ quantity? }</summary>
    [HttpPost("{id:int}/approve")]
    [RequireRole("admin")]
    public async Task<IActionResult> Approve(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryRequestApproveDto? request, CancellationToken ct)
    {
        await requests.ApproveAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ remarks }</summary>
    [HttpPost("{id:int}/reject")]
    [RequireRole("admin")]
    public async Task<IActionResult> Reject(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryRequestRejectDto? request, CancellationToken ct)
    {
        await requests.RejectAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }
}
