using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Boards;

namespace SchoolERP.API.Controllers;

/// <summary>/api/boards: boards, affiliation records and versioned board rules (boards.routes.js; admin, reads included).</summary>
[ApiController]
[Route("api/boards")]
[RequireRole("admin")]
public sealed class BoardsController(IBoardAdminService admin, IBoardService boards, ICurrentUser user) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await admin.ListAsync(ct));

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken ct) => Ok(await admin.AnalyticsAsync(ct));

    /// <summary>{ isEnabled }</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Toggle(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardToggleRequestDto? request, CancellationToken ct)
    {
        await admin.SetEnabledAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ boardId, branchId?, affiliationNo, validFrom, validTo, sourceRef, status }</summary>
    [HttpPost("affiliations")]
    public async Task<IActionResult> CreateAffiliation([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardAffiliationRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await admin.CreateAffiliationAsync(request.OrEmpty(), ct) });

    [HttpPut("affiliations/{id:int}")]
    public async Task<IActionResult> UpdateAffiliation(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardAffiliationRequestDto? request, CancellationToken ct)
    {
        await admin.UpdateAffiliationAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ sourceRef }: records that this version was checked against the board's publication.</summary>
    [HttpPut("rules/{ruleId:int}/verify")]
    public async Task<IActionResult> VerifyRule(int ruleId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardRuleVerifyRequestDto? request, CancellationToken ct)
    {
        await boards.VerifyRuleAsync(ruleId, request?.SourceRef, user.Name, ct);
        return Ok(new { ok = true });
    }

    /// <summary>Every version of every rule of the board (id or name), with its history.</summary>
    [HttpGet("{id}/rules")]
    public async Task<IActionResult> Rules(string id, CancellationToken ct) => Ok(await boards.ListRulesAsync(JsonValue.Create(id), ct));

    /// <summary>{ ruleType, scopeKey, effectiveYearId?, payload, sourceRef?, changeNote? }: adds the next version.</summary>
    [HttpPost("{id}/rules")]
    public async Task<IActionResult> SaveRule(string id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardRuleRequestDto? request, CancellationToken ct)
    {
        var r = request.OrEmpty();
        var ruleId = await boards.SaveRuleAsync(JsonValue.Create(id), r.RuleType, string.IsNullOrEmpty(r.ScopeKey) ? "default" : r.ScopeKey,
            r.EffectiveYearId is { } y && y != 0 ? y : null, r.Payload, r.SourceRef, r.ChangeNote, user.Name, ct);
        return StatusCode(201, new { id = ruleId });
    }
}
