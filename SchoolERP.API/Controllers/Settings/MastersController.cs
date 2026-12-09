using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/masters: the lists the forms offer as dropdowns (relation, religion, nationality...) and the documents each process asks
/// for. Every signed-in staff login reads them, since the forms need the options; only an admin changes them (masters.js).
/// </summary>
[ApiController]
[Route("api/masters")]
public sealed class MastersController(IMastersService masters) : ControllerBase
{
    private static readonly MasterItemRequestDto NoItem = new(null, null, null, null, null);
    private static readonly MasterTypeRequestDto NoType = new(null, null, null);

    /// <summary>?type= one list's key. { types: [{ id, key, label, documents, system, sortOrder }], items: { key: [...] } }</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? type, CancellationToken ct) => Ok(await masters.ListAsync(type, ct));

    // ---- options

    /// <summary>{ type (the list key), name, required? }</summary>
    [HttpPost]
    [RequireRole("admin")]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MasterItemRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await masters.CreateAsync(request ?? NoItem, ct) });

    /// <summary>{ name?, active?, required?, sortOrder? }</summary>
    [HttpPut("{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MasterItemRequestDto? request, CancellationToken ct)
    {
        await masters.UpdateAsync(id, request ?? NoItem, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await masters.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- the lists themselves

    /// <summary>{ label, documents? }: a list of the school's own. Returns { id, key }.</summary>
    [HttpPost("types")]
    [RequireRole("admin")]
    public async Task<IActionResult> CreateType([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MasterTypeRequestDto? request, CancellationToken ct)
    {
        var (id, key) = await masters.CreateTypeAsync(request ?? NoType, ct);
        return StatusCode(201, new { id, key });
    }

    /// <summary>{ label?, sortOrder? }</summary>
    [HttpPut("types/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> UpdateType(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MasterTypeRequestDto? request, CancellationToken ct)
    {
        await masters.UpdateTypeAsync(id, request ?? NoType, ct);
        return Ok(new { ok = true });
    }

    /// <summary>Deletes a list the school added, with its options.</summary>
    [HttpDelete("types/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> DeleteType(int id, CancellationToken ct)
    {
        await masters.DeleteTypeAsync(id, ct);
        return Ok(new { ok = true });
    }
}
