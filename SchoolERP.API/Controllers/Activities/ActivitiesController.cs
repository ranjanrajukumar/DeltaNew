using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Activities;

namespace SchoolERP.API.Controllers;

/// <summary>/api/activities (activities.routes.js): every staff role reads; admins and teachers organise; admins and accountants bill.</summary>
[ApiController]
[Route("api/activities")]
public sealed class ActivitiesController(IActivityService activities) : ControllerBase
{
    /// <summary>?kind=&amp;status=&amp;classId=&amp;from=&amp;to=</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? kind, [FromQuery] string? status, [FromQuery] string? classId, [FromQuery] string? from, [FromQuery] string? to, CancellationToken ct) =>
        Ok(await activities.ListAsync(kind, status, QueryValue.Id(classId), from, to, ct));

    /// <summary>?from=&amp;to=</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] string? from, [FromQuery] string? to, CancellationToken ct) =>
        Ok(await activities.SummaryAsync(from, to, ct));

    [HttpPost]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await activities.CreateAsync(request.OrEmpty(), ct) });

    [HttpPut("{id:int}")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityRequestDto? request, CancellationToken ct)
    {
        await activities.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ status }</summary>
    [HttpPost("{id:int}/status")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Status(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityStatusRequestDto? request, CancellationToken ct)
    {
        await activities.SetStatusAsync(id, request.OrEmpty().Status, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await activities.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("{id:int}/participants")]
    public async Task<IActionResult> Participants(int id, CancellationToken ct) => Ok(await activities.ParticipantsAsync(id, ct));

    /// <summary>{ studentIds: [] } or { classId }</summary>
    [HttpPost("{id:int}/participants")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Register(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityRegisterRequestDto? request, CancellationToken ct) =>
        StatusCode(201, await activities.RegisterAsync(id, request.OrEmpty(), ct));

    [HttpDelete("{id:int}/participants/{studentId:int}")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Withdraw(int id, int studentId, CancellationToken ct)
    {
        await activities.WithdrawAsync(id, studentId, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ records: [{ studentId, status }] }</summary>
    [HttpPost("{id:int}/attendance")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Attendance(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityAttendanceRequestDto? request, CancellationToken ct) =>
        Ok(new { saved = await activities.MarkAttendanceAsync(id, request.OrEmpty().Records, ct) });

    /// <summary>{ result, remarks }</summary>
    [HttpPut("{id:int}/participants/{studentId:int}/result")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Result(int id, int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityResultRequestDto? request, CancellationToken ct)
    {
        await activities.SetResultAsync(id, studentId, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ consent: given|declined|pending }</summary>
    [HttpPut("{id:int}/participants/{studentId:int}/consent")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Consent(int id, int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActivityConsentRequestDto? request, CancellationToken ct)
    {
        await activities.SetConsentAsync(id, studentId, request.OrEmpty().Consent, ct);
        return Ok(new { ok = true });
    }

    /// <summary>Bills the activity fee to everyone who is going.</summary>
    [HttpPost("{id:int}/bill")]
    [RequireRole("admin", "accountant")]
    public async Task<IActionResult> Bill(int id, CancellationToken ct) => Ok(await activities.BillAsync(id, ct));
}
