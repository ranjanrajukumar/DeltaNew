using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Admissions;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/public: the school website's enquiry form (admissions/public.routes.js). The only unauthenticated write: nothing it
/// creates is visible to the public, and each address may send only a few per hour so the form cannot flood the office.
/// </summary>
[ApiController]
[Route("api/public")]
public sealed class PublicAdmissionsController(IAdmissionsService admissions) : ControllerBase
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);
    private const int MaxPerAddress = 5;
    private static readonly ConcurrentDictionary<string, (int Count, DateTime ResetAt)> Seen = new();

    /// <summary>Counts this request against its address; 429 once the hourly allowance is used up.</summary>
    private void Limit()
    {
        var key = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var now = DateTime.UtcNow;
        var allowed = true;
        Seen.AddOrUpdate(key, _ => (1, now + Window), (_, e) =>
        {
            if (e.ResetAt <= now) return (1, now + Window);
            if (e.Count >= MaxPerAddress) { allowed = false; return e; }
            return (e.Count + 1, e.ResetAt);
        });
        if (!allowed) throw new HttpException(429, "Too many applications from this address. Please try again later.");
    }

    /// <summary>Classes to apply for: [{ id, label }].</summary>
    [HttpGet("classes")]
    public async Task<IActionResult> Classes(CancellationToken ct) => Ok(await admissions.PublicClassesAsync(ct));

    /// <summary>{ applicantName, dob?, gender?, guardianName, guardianPhone, classId, remarks?, ...a few contact details }</summary>
    [HttpPost("apply")]
    public async Task<IActionResult> Apply([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct)
    {
        Limit();
        await admissions.PublicApplyAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }
}
