using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class TransportRepository(ApplicationDbContext db) : ITransportRepository
{
    private DbSet<StudentTransport> Riders => db.Set<StudentTransport>();

    public Task<List<Vehicle>> VehiclesAsync(CancellationToken ct = default) =>
        db.Set<Vehicle>().AsNoTracking().OrderBy(v => v.RegNo).ToListAsync(ct);

    public async Task<Dictionary<int, int>> SeatsTakenByVehicleAsync(CancellationToken ct = default) =>
        (await Riders.Join(db.Set<TransportRoute>().Where(r => r.VehicleId != null), t => t.RouteId, r => r.Id, (t, r) => r.VehicleId!.Value)
            .GroupBy(v => v).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
        .ToDictionary(x => x.Key, x => x.Count);

    public Task<List<TransportStaff>> StaffWithVehicleAsync(CancellationToken ct = default) =>
        db.Set<TransportStaff>().AsNoTracking().Include(s => s.Vehicle).OrderBy(s => s.Name).ToListAsync(ct);

    public Task<List<TransportRoute>> RoutesWithDetailsAsync(CancellationToken ct = default) =>
        db.Set<TransportRoute>().AsNoTracking().Include(r => r.Vehicle).Include(r => r.TransportStops).Include(r => r.StudentTransports)
            .OrderBy(r => r.Name).AsSplitQuery().ToListAsync(ct);

    public Task<List<TransportStop>> StopsWithRouteAsync(CancellationToken ct = default) =>
        db.Set<TransportStop>().AsNoTracking().Include(s => s.TransportRoute).Where(s => s.TransportRoute != null)
            .OrderBy(s => s.RouteId).ThenBy(s => s.Sequence).ToListAsync(ct);

    public Task<List<VehicleMaintenance>> MaintenanceAsync(CancellationToken ct = default) =>
        db.Set<VehicleMaintenance>().AsNoTracking().Include(m => m.Vehicle).Where(m => m.Vehicle != null)
            .OrderByDescending(m => m.ServiceDate).ThenByDescending(m => m.Id).ToListAsync(ct);

    public Task<TransportRoute?> FindRouteAsync(int id, CancellationToken ct = default) => db.Set<TransportRoute>().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<TransportStop?> FindStopAsync(int id, CancellationToken ct = default) => db.Set<TransportStop>().FirstOrDefaultAsync(s => s.Id == id, ct);

    public void RemoveRoute(TransportRoute route) => db.Set<TransportRoute>().Remove(route);

    public void RemoveStop(TransportStop stop) => db.Set<TransportStop>().Remove(stop);

    public Task<bool> RouteHasRidersAsync(int routeId, CancellationToken ct = default) => Riders.AnyAsync(t => t.RouteId == routeId, ct);

    public Task<bool> StopHasRidersAsync(int stopId, CancellationToken ct = default) => Riders.AnyAsync(t => t.StopId == stopId, ct);

    public Task<List<StudentTransport>> AssignmentsAsync(int? routeId, CancellationToken ct = default) =>
        Riders.AsNoTracking().Include(t => t.Student).Include(t => t.TransportRoute).Include(t => t.TransportStop)
            .Where(t => t.Student != null && t.TransportRoute != null && t.TransportStop != null && (routeId == null || t.RouteId == routeId))
            .OrderBy(t => t.RouteId).ThenBy(t => t.StopId).ToListAsync(ct);

    public Task<TransportRoute?> LockRouteAsync(int id, CancellationToken ct = default) =>
        db.Set<TransportRoute>().FromSql($"SELECT * FROM transport_routes WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<TransportStop?> StopAsync(int id, CancellationToken ct = default) =>
        db.Set<TransportStop>().AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<Vehicle?> LockVehicleAsync(int id, CancellationToken ct = default) =>
        db.Set<Vehicle>().FromSql($"SELECT * FROM vehicles WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<int> SeatsTakenAsync(int vehicleId, int exceptStudentId, CancellationToken ct = default) =>
        Riders.CountAsync(t => t.StudentId != exceptStudentId && db.Set<TransportRoute>().Any(r => r.Id == t.RouteId && r.VehicleId == vehicleId), ct);

    public Task<StudentTransport?> FindAssignmentAsync(int studentId, CancellationToken ct = default) =>
        Riders.FirstOrDefaultAsync(t => t.StudentId == studentId, ct);

    public void AddAssignment(StudentTransport row) => Riders.Add(row);

    public void RemoveAssignment(StudentTransport row) => Riders.Remove(row);

    public Task<int> RiderCountAsync(CancellationToken ct = default) => Riders.CountAsync(ct);

    public Task<List<TransportRoute>> FeeRoutesAsync(CancellationToken ct = default) =>
        db.Set<TransportRoute>().AsNoTracking().Where(r => r.MonthlyFee > 0).OrderBy(r => r.Id).ToListAsync(ct);

    public Task<List<int>> ActiveRidersAsync(int routeId, CancellationToken ct = default) =>
        Riders.Where(t => t.RouteId == routeId && t.Student != null && t.Student.Status == "active").Select(t => t.StudentId).ToListAsync(ct);

    public Task<List<StudentTransport>> RosterAsync(int routeId, CancellationToken ct = default) =>
        Riders.AsNoTracking().Include(t => t.Student).Include(t => t.TransportStop)
            .Where(t => t.RouteId == routeId && t.Student != null && t.Student.Status == "active" && t.TransportStop != null)
            .OrderBy(t => t.TransportStop!.Sequence).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<List<TransportAttendance>> MarksAsync(DateOnly date, string trip, IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        db.Set<TransportAttendance>().AsNoTracking().Where(m => m.Date == date && m.Trip == trip && studentIds.Contains(m.StudentId)).ToListAsync(ct);

    public Task<TransportAttendance?> FindMarkAsync(int studentId, DateOnly date, string trip, CancellationToken ct = default) =>
        db.Set<TransportAttendance>().FirstOrDefaultAsync(m => m.StudentId == studentId && m.Date == date && m.Trip == trip, ct);

    public void AddMark(TransportAttendance mark) => db.Set<TransportAttendance>().Add(mark);

    public async Task<decimal> MaintenanceCostAsync(CancellationToken ct = default) =>
        await db.Set<VehicleMaintenance>().SumAsync(m => (decimal?)m.Cost, ct) ?? 0;

    public Task<List<VehicleMaintenance>> MaintenanceDueByAsync(DateOnly day, CancellationToken ct = default) =>
        db.Set<VehicleMaintenance>().AsNoTracking().Include(m => m.Vehicle).Where(m => m.NextDue <= day && m.Vehicle != null)
            .OrderBy(m => m.NextDue).ToListAsync(ct);

    public Task<VehicleTracker?> TrackerForKeyAsync(string key, CancellationToken ct = default) =>
        db.Set<VehicleTracker>().AsNoTracking().Include(t => t.Vehicle)
            .FirstOrDefaultAsync(t => t.ApiKey == key && t.Vehicle != null && t.Vehicle.Status == "active", ct);

    public void AddLocation(VehicleLocation location) => db.Set<VehicleLocation>().Add(location);

    public Task PruneLocationsAsync(int vehicleId, DateTime before, CancellationToken ct = default) =>
        db.Set<VehicleLocation>().Where(l => l.VehicleId == vehicleId && l.RecordedAt < before)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Delstatus, true).SetProperty(l => l.Delondt, DateTime.UtcNow), ct);

    public Task<List<Vehicle>> ActiveVehiclesWithTrackerAsync(CancellationToken ct = default) =>
        db.Set<Vehicle>().AsNoTracking().Include(v => v.VehicleTracker).Where(v => v.Status == "active").OrderBy(v => v.RegNo).ToListAsync(ct);

    public Task<List<TransportRoute>> RoutesAsync(CancellationToken ct = default) =>
        db.Set<TransportRoute>().AsNoTracking().OrderBy(r => r.Id).ToListAsync(ct);

    public Task<VehicleLocation?> LastLocationAsync(int vehicleId, CancellationToken ct = default) =>
        db.Set<VehicleLocation>().AsNoTracking().Where(l => l.VehicleId == vehicleId).OrderByDescending(l => l.RecordedAt).FirstOrDefaultAsync(ct);

    public Task<List<VehicleLocation>> TrailAsync(int vehicleId, DateTime since, CancellationToken ct = default) =>
        db.Set<VehicleLocation>().AsNoTracking().Where(l => l.VehicleId == vehicleId && l.RecordedAt >= since)
            .OrderBy(l => l.RecordedAt).Take(1000).ToListAsync(ct);

    public Task<bool> VehicleExistsAsync(int id, CancellationToken ct = default) => db.Set<Vehicle>().AnyAsync(v => v.Id == id, ct);

    public Task<TransportRoute?> RouteByNameWithVehicleAsync(string name, CancellationToken ct = default) =>
        db.Set<TransportRoute>().AsNoTracking().Include(r => r.Vehicle).FirstOrDefaultAsync(r => r.Name == name, ct);

    public Task<VehicleTracker?> FindTrackerAsync(int vehicleId, CancellationToken ct = default) =>
        db.Set<VehicleTracker>().FirstOrDefaultAsync(t => t.VehicleId == vehicleId, ct);

    public void AddTracker(VehicleTracker tracker) => db.Set<VehicleTracker>().Add(tracker);

    public Task<List<VehicleTracker>> TrackersAsync(CancellationToken ct = default) =>
        db.Set<VehicleTracker>().AsNoTracking().OrderBy(t => t.VehicleId).ToListAsync(ct);
}
