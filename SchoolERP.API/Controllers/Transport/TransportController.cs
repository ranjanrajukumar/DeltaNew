using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Transport;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/transport: riders, boarding attendance, transport fees, the fleet summary and live GPS (transport.routes.js). Every staff
/// role reads; changes are per endpoint. A teacher reaches only attendance, routes and stops (ApiAccessMiddleware).
/// </summary>
[ApiController]
[Route("api/transport")]
public sealed class TransportController(ITransportService transport, ICurrentUser user) : ControllerBase
{
    // ---- riders

    /// <summary>?routeId=</summary>
    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments([FromQuery] string? routeId, CancellationToken ct) =>
        Ok(await transport.AssignmentsAsync(QueryValue.Id(routeId), ct));

    /// <summary>{ studentId, routeId, stopId, startDate?, tripType?, authorizedPickupName?, authorizedPickupPhone?, remarks? }</summary>
    [HttpPost("assignments")]
    [RequireRole("admin")]
    public async Task<IActionResult> Assign([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] TransportAssignmentRequestDto? request, CancellationToken ct)
    {
        await transport.AssignStudentAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }

    [HttpDelete("assignments/{studentId:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Unassign(int studentId, CancellationToken ct)
    {
        await transport.UnassignStudentAsync(studentId, ct);
        return Ok(new { ok = true });
    }

    // ---- boarding attendance

    /// <summary>?routeId=&amp;date=&amp;trip=morning|evening</summary>
    [HttpGet("attendance")]
    public async Task<IActionResult> Roster([FromQuery] string? routeId, [FromQuery] string? date, [FromQuery] string? trip, CancellationToken ct) =>
        Ok(await transport.RosterAsync(routeId, date, trip, ct));

    /// <summary>{ date, trip: morning|evening, records: [{ studentId, status: boarded|absent }] }</summary>
    [HttpPost("attendance")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> SaveAttendance([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] TransportAttendanceRequestDto? request, CancellationToken ct)
    {
        await transport.SaveAttendanceAsync(request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    // ---- fees and summary

    /// <summary>{ month: "YYYY-MM", dueDate? }: bills every rider their route's monthly fee.</summary>
    [HttpPost("fees/generate")]
    [RequireRole("admin", "accountant")]
    public async Task<IActionResult> GenerateFees([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MonthlyFeesRequestDto? request, CancellationToken ct) =>
        Ok(await transport.GenerateFeesAsync(request.OrEmpty(), ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await transport.SummaryAsync(ct));

    // ---- live GPS

    [HttpGet("tracking")]
    public async Task<IActionResult> Tracking(CancellationToken ct) => Ok(await transport.LiveFleetAsync(ct));

    /// <summary>{ vehicleId: apiKey }. A key is all a GPS unit needs to report, so only a built-in admin (not a custom role) sees them.</summary>
    [HttpGet("tracking/keys")]
    public async Task<IActionResult> TrackerKeys(CancellationToken ct) =>
        BuiltInAdmin() ? Ok(await transport.TrackerKeysAsync(ct)) : Forbidden();

    /// <summary>?hours= (1-24, default 2): where the bus has been, oldest first.</summary>
    [HttpGet("tracking/{vehicleId:int}/trail")]
    public async Task<IActionResult> Trail(int vehicleId, [FromQuery] string? hours, CancellationToken ct) =>
        Ok(await transport.TrailAsync(vehicleId, hours, ct));

    /// <summary>Creates or replaces the vehicle's GPS key (the old unit stops working at once): { apiKey }.</summary>
    [HttpPost("tracking/{vehicleId:int}/key")]
    public async Task<IActionResult> IssueKey(int vehicleId, CancellationToken ct) =>
        BuiltInAdmin() ? Ok(await transport.IssueTrackerKeyAsync(vehicleId, ct)) : Forbidden();

    private bool BuiltInAdmin() => user.Role == "admin" && string.IsNullOrEmpty(user.CustomRole);

    private ObjectResult Forbidden() => StatusCode(403, new { error = "Forbidden" });
}
