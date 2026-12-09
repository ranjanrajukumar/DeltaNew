using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Clinic visits, incidents and safety inspections (EF Core).</summary>
public interface ISafetyRepository
{
    /// <summary>Latest visit first (read-only).</summary>
    Task<List<ClinicVisit>> VisitsAsync(CancellationToken ct = default);
    /// <summary>Latest incident first (read-only).</summary>
    Task<List<Incident>> IncidentsAsync(CancellationToken ct = default);
    /// <summary>"First Last" of each of these students that still exists (a missing or deleted student has no entry).</summary>
    Task<Dictionary<int, string>> StudentNamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    /// <summary>Visits on or after the day, optionally only with this outcome.</summary>
    Task<int> VisitCountSinceAsync(DateOnly from, string? outcome, CancellationToken ct = default);
    /// <summary>Open incidents, optionally only of this severity.</summary>
    Task<int> OpenIncidentCountAsync(string? severity, CancellationToken ct = default);
    /// <summary>Every inspection, latest first (read-only).</summary>
    Task<List<SafetyInspection>> InspectionsLatestFirstAsync(CancellationToken ct = default);
}
