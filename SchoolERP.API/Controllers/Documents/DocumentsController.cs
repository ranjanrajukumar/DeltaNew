using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Documents;

namespace SchoolERP.API.Controllers;

/// <summary>/api/documents (documents.routes.js): certificates, their wording, and ID cards. Admin only (ApiAccessMiddleware).</summary>
[ApiController]
[Route("api/documents")]
public sealed class DocumentsController(IDocumentService documents, IDocumentTemplateService templates, IIdCardDesignService design) : ControllerBase
{
    // ---- certificate wording

    [HttpGet("templates")]
    public async Task<IActionResult> Templates(CancellationToken ct) => Ok(await templates.ListAsync(ct));

    /// <summary>{ body }</summary>
    [HttpPut("templates/{type}")]
    public async Task<IActionResult> SaveTemplate(string type, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DocumentTemplateRequestDto? request, CancellationToken ct)
    {
        await templates.SaveAsync(type, request.OrEmpty().Body, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("templates/{type}")]
    public async Task<IActionResult> ResetTemplate(string type, CancellationToken ct)
    {
        await templates.ResetAsync(type, ct);
        return Ok(new { ok = true });
    }

    // ---- requests

    /// <summary>?status=&amp;type=&amp;studentId=</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? type, [FromQuery] string? studentId, CancellationToken ct) =>
        Ok(await documents.ListAsync(status, type, QueryValue.Id(studentId), ct));

    // ---- ID cards

    [HttpGet("id-card-design")]
    public async Task<IActionResult> Design(CancellationToken ct) => Ok(new { design = await design.GetAsync(ct), fields = design.Fields });

    [HttpPut("id-card-design")]
    public async Task<IActionResult> SaveDesign([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] IdCardDesignDto? request, CancellationToken ct) =>
        Ok(new { design = await design.SaveAsync(request.OrEmpty(), ct) });

    [HttpDelete("id-card-design")]
    public async Task<IActionResult> ResetDesign(CancellationToken ct) => Ok(new { design = await design.ResetAsync(ct) });

    /// <summary>?staffId=&amp;departmentId=</summary>
    [HttpGet("staff-id-cards")]
    public async Task<IActionResult> StaffIdCards([FromQuery] string? staffId, [FromQuery] string? departmentId, CancellationToken ct) =>
        Ok(await documents.StaffIdCardsAsync(QueryValue.Id(staffId), QueryValue.Id(departmentId), ct));

    /// <summary>?classId=&amp;studentId=</summary>
    [HttpGet("id-cards")]
    public async Task<IActionResult> IdCards([FromQuery] string? classId, [FromQuery] string? studentId, CancellationToken ct) =>
        Ok(await documents.IdCardsAsync(QueryValue.Id(classId), QueryValue.Id(studentId), ct));

    /// <summary>{ studentId, type, purpose? }</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DocumentRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await documents.CreateAsync(request.OrEmpty(), "staff", ct) });

    /// <summary>{ remarks?, conduct?, leavingDate?, leavingReason?, override? }</summary>
    [HttpPost("{id:int}/issue")]
    public async Task<IActionResult> Issue(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DocumentIssueRequestDto? request, CancellationToken ct) =>
        Ok(await documents.IssueAsync(id, request.OrEmpty(), ct));

    /// <summary>{ remarks }</summary>
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DocumentRejectRequestDto? request, CancellationToken ct)
    {
        await documents.RejectAsync(id, request.OrEmpty().Remarks, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("{id:int}/print")]
    public async Task<IActionResult> Print(int id, CancellationToken ct) => Ok(await documents.PrintableAsync(id, null, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await documents.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }
}
