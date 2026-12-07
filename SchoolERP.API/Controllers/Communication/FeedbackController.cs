using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Communication;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/feedback (feedback.routes.js), the staff side: any staff login sends; an admin sees and answers everything; a class teacher
/// or department head handles the level-1 grievances that are theirs. Who may act is checked in the service.
/// </summary>
[ApiController]
[Route("api/feedback")]
public sealed class FeedbackController(IFeedbackService feedback) : ControllerBase
{
    [HttpGet("categories")]
    public IActionResult Categories() => Ok(feedback.Categories);

    [HttpGet("meta")]
    public async Task<IActionResult> Meta(CancellationToken ct) => Ok(await feedback.MetaAsync(ct));

    /// <summary>?kind=&amp;status=</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? kind, [FromQuery] string? status, CancellationToken ct) =>
        Ok(await feedback.ListAsync(kind, status, ct));

    /// <summary>{ kind, category, subject, details, rating?, anonymous? }</summary>
    [HttpPost]
    public async Task<IActionResult> Submit([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeedbackRequestDto? request, CancellationToken ct) =>
        StatusCode(201, await feedback.SubmitAsync(request.OrEmpty(), null, "staff", ct));

    /// <summary>{ status?, priority?, response? }</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Respond(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeedbackRespondRequestDto? request, CancellationToken ct)
    {
        await feedback.RespondAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ note }</summary>
    [HttpPost("{id:int}/escalate")]
    public async Task<IActionResult> Escalate(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeedbackEscalateRequestDto? request, CancellationToken ct)
    {
        await feedback.EscalateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }
}
