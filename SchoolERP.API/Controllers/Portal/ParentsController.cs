using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Portal;

namespace SchoolERP.API.Controllers;

/// <summary>/api/parents (parents.routes.js): parent logins, their profiles and linked children. Admin only (ApiAccessMiddleware).</summary>
[ApiController]
[Route("api/parents")]
public sealed class ParentsController(IParentService parents) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await parents.ListAsync(ct));

    /// <summary>{ name, email, phone?, password, alternatePhone?, occupation?, employer?, nationalId?, address?, city?, state?, pincode? }</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ParentRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await parents.CreateAsync(request.OrEmpty(), ct) });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ParentRequestDto? request, CancellationToken ct)
    {
        await parents.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await parents.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ studentId, relation? }</summary>
    [HttpPost("{id:int}/students")]
    public async Task<IActionResult> Link(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ParentLinkRequestDto? request, CancellationToken ct)
    {
        await parents.LinkStudentAsync(id, request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }

    [HttpDelete("{id:int}/students/{studentId:int}")]
    public async Task<IActionResult> Unlink(int id, int studentId, CancellationToken ct)
    {
        await parents.UnlinkStudentAsync(id, studentId, ct);
        return Ok(new { ok = true });
    }
}
