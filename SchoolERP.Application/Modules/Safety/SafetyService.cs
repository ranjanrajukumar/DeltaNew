using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Safety;

namespace SchoolERP.Application.Modules.Safety;

/// <summary>Health and safety (the Node app's safety.service.js): clinic visits and incidents with student names, and the health report.</summary>
public sealed class SafetyService(ISafetyRepository safety) : ISafetyService
{
    public async Task<List<ClinicVisitResponseDto>> VisitsAsync(CancellationToken ct = default)
    {
        var visits = await safety.VisitsAsync(ct);
        var names = await safety.StudentNamesAsync(visits.Select(v => v.StudentId).Distinct().ToList(), ct);
        return visits.Select(v => new ClinicVisitResponseDto(
            v.Id, v.StudentId, v.VisitDate, v.Complaint, v.Treatment, v.Medication, v.Outcome, v.ParentInformed,
            names.GetValueOrDefault(v.StudentId)).WithAudit(v)).ToList();
    }

    public async Task<List<IncidentResponseDto>> IncidentsAsync(CancellationToken ct = default)
    {
        var incidents = await safety.IncidentsAsync(ct);
        var names = await safety.StudentNamesAsync(incidents.Where(i => i.StudentId != null).Select(i => i.StudentId!.Value).Distinct().ToList(), ct);
        return incidents.Select(i => new IncidentResponseDto(
            i.Id, i.IncidentDate, i.StudentId, i.Location, i.Severity, i.Description, i.ActionTaken, i.Status,
            i.StudentId is { } s ? names.GetValueOrDefault(s) : null).WithAudit(i)).ToList();
    }

    /// <summary>Counts for the Health &amp; Safety report: this month's clinic use, open incidents, inspections failed or overdue.</summary>
    public async Task<HealthSummaryDto> SummaryAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        var month = new DateOnly(today.Year, today.Month, 1);
        var visits = await safety.VisitCountSinceAsync(month, null, ct);
        var sentHome = await safety.VisitCountSinceAsync(month, "sent_home", ct);
        var open = await safety.OpenIncidentCountAsync(null, ct);
        var serious = await safety.OpenIncidentCountAsync("serious", ct);
        // Only the latest inspection of each area counts: an old failure that was re-inspected is no longer a problem.
        var areas = (await safety.InspectionsLatestFirstAsync(ct)).GroupBy(i => i.Area).Select(g => g.First()).ToList();

        return new HealthSummaryDto(
            visits, sentHome, open, serious,
            areas.Where(i => i.Result != "pass").Select(i => new SafetyAreaActionDto(i.Id, i.Area, i.Result, i.InspectionDate)).ToList(),
            areas.Where(i => i.NextDue is { } due && due < today).Select(i => new SafetyAreaOverdueDto(i.Id, i.Area, i.NextDue)).ToList());
    }
}
