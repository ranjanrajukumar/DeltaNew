using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class SafetyRepository(ApplicationDbContext db) : ISafetyRepository
{
    public Task<List<ClinicVisit>> VisitsAsync(CancellationToken ct = default) =>
        db.Set<ClinicVisit>().AsNoTracking().OrderByDescending(v => v.VisitDate).ThenByDescending(v => v.Id).ToListAsync(ct);

    public Task<List<Incident>> IncidentsAsync(CancellationToken ct = default) =>
        db.Set<Incident>().AsNoTracking().OrderByDescending(i => i.IncidentDate).ThenByDescending(i => i.Id).ToListAsync(ct);

    public async Task<Dictionary<int, string>> StudentNamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        (await db.Set<Student>().AsNoTracking().Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.FirstName, s.LastName }).ToListAsync(ct))
        .ToDictionary(s => s.Id, s => $"{s.FirstName} {s.LastName}");

    public Task<int> VisitCountSinceAsync(DateOnly from, string? outcome, CancellationToken ct = default) =>
        db.Set<ClinicVisit>().CountAsync(v => v.VisitDate >= from && (outcome == null || v.Outcome == outcome), ct);

    public Task<int> OpenIncidentCountAsync(string? severity, CancellationToken ct = default) =>
        db.Set<Incident>().CountAsync(i => i.Status == "open" && (severity == null || i.Severity == severity), ct);

    public Task<List<SafetyInspection>> InspectionsLatestFirstAsync(CancellationToken ct = default) =>
        db.Set<SafetyInspection>().AsNoTracking().OrderByDescending(i => i.InspectionDate).ThenByDescending(i => i.Id).ToListAsync(ct);
}
