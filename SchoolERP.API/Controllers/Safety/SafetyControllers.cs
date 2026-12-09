using Microsoft.AspNetCore.Mvc;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Safety;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

// /api/safety (safety.routes.js), mounted behind requireRole('admin'): health and safety records belong to the school office.

/// <summary>/api/safety/visits: clinic visits, latest first; the list adds studentName.</summary>
[Route("api/safety/visits")]
[RequireRole("admin")]
public sealed class SafetyVisitsController(ICrudService<ClinicVisit> crud, ISafetyService safety)
    : CrudController<ClinicVisit, ClinicVisitRequestDto>(crud)
{
    protected override string[] Fields => ["studentId", "visitDate", "complaint", "treatment", "medication", "outcome", "parentInformed"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await safety.VisitsAsync(ct);
}

/// <summary>/api/safety/incidents: incidents, latest first; the list adds studentName.</summary>
[Route("api/safety/incidents")]
[RequireRole("admin")]
public sealed class SafetyIncidentsController(ICrudService<Incident> crud, ISafetyService safety)
    : CrudController<Incident, IncidentRequestDto>(crud)
{
    protected override string[] Fields => ["incidentDate", "studentId", "location", "severity", "description", "actionTaken", "status"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await safety.IncidentsAsync(ct);
}

/// <summary>/api/safety/inspections: safety inspections, newest first.</summary>
[Route("api/safety/inspections")]
[RequireRole("admin")]
public sealed class SafetyInspectionsController(ICrudService<SafetyInspection> crud)
    : CrudController<SafetyInspection, SafetyInspectionRequestDto>(crud)
{
    protected override string[] Fields => ["inspectionDate", "area", "inspector", "result", "notes", "nextDue"];
}

/// <summary>/api/safety/summary: the Health &amp; Safety report.</summary>
[ApiController]
[Route("api/safety")]
[RequireRole("admin")]
public sealed class SafetyController(ISafetyService safety) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await safety.SummaryAsync(ct));
}
