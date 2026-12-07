using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Fees;

namespace SchoolERP.API.Controllers;

/// <summary>/api/fee-groups: reusable bundles of fee items applied to a class (finance/feeGroups.routes.js; admin and accountant).</summary>
[ApiController]
[Route("api/fee-groups")]
[RequireRole("admin", "accountant")]
public sealed class FeeGroupsController(IFeeGroupsService groups) : ControllerBase
{
    /// <summary>Every group with its items and total.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await groups.ListAsync(ct));

    /// <summary>{ name, description? }</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeGroupRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await groups.SaveAsync(null, request.OrEmpty(), ct) });

    /// <summary>{ name, description? }</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeGroupRequestDto? request, CancellationToken ct)
    {
        await groups.SaveAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await groups.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ title, amount, dueDate? }</summary>
    [HttpPost("{id:int}/items")]
    public async Task<IActionResult> AddItem(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeGroupItemRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await groups.AddItemAsync(id, request.OrEmpty(), ct) });

    [HttpDelete("{id:int}/items/{itemId:int}")]
    public async Task<IActionResult> DeleteItem(int id, int itemId, CancellationToken ct)
    {
        await groups.DeleteItemAsync(id, itemId, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ classId, bill? } : adds the items to the class's fee structure and optionally bills its active students.</summary>
    [HttpPost("{id:int}/apply")]
    public async Task<IActionResult> Apply(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeGroupApplyRequestDto? request, CancellationToken ct) =>
        Ok(await groups.ApplyAsync(id, request.OrEmpty(), ct));
}
