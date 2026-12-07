using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Transport;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/device/location: the endpoint a bus's GPS unit calls (transport.routes.js trackerRouter). It carries the vehicle's key in
/// the x-tracker-key header instead of a user token, so /api/device is open in ApiAccessMiddleware.
/// </summary>
[ApiController]
[Route("api/device")]
public sealed class TrackerController(ITransportService transport) : ControllerBase
{
    /// <summary>x-tracker-key: &lt;key&gt;  { latitude, longitude, speed?, time? }</summary>
    [HttpPost("location")]
    public async Task<IActionResult> Location(
        [FromHeader(Name = "x-tracker-key")] string? key,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] VehicleLocationRequestDto? request,
        CancellationToken ct)
    {
        var vehicle = await transport.VehicleForKeyAsync(key ?? "", ct);
        if (vehicle is null) return Unauthorized(new { error = "Unknown tracker key" });
        await transport.RecordLocationAsync(vehicle, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }
}
