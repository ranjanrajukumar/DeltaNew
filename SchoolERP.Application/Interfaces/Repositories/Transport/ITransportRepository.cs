using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Vehicles, routes, stops, riders, boarding attendance, maintenance and GPS tracking (EF Core).</summary>
public interface ITransportRepository
{
    // ---- lists for the crud routes
    Task<List<Vehicle>> VehiclesAsync(CancellationToken ct = default);
    /// <summary>Riders per vehicle: students on any route the vehicle serves.</summary>
    Task<Dictionary<int, int>> SeatsTakenByVehicleAsync(CancellationToken ct = default);
    Task<List<TransportStaff>> StaffWithVehicleAsync(CancellationToken ct = default);
    /// <summary>Routes by name with vehicle, stops and riders (read-only).</summary>
    Task<List<TransportRoute>> RoutesWithDetailsAsync(CancellationToken ct = default);
    /// <summary>Stops by route and sequence with their route (read-only).</summary>
    Task<List<TransportStop>> StopsWithRouteAsync(CancellationToken ct = default);
    /// <summary>Maintenance, latest service first, with the vehicle (read-only).</summary>
    Task<List<VehicleMaintenance>> MaintenanceAsync(CancellationToken ct = default);

    Task<TransportRoute?> FindRouteAsync(int id, CancellationToken ct = default);
    Task<TransportStop?> FindStopAsync(int id, CancellationToken ct = default);
    void RemoveRoute(TransportRoute route);
    void RemoveStop(TransportStop stop);
    Task<bool> RouteHasRidersAsync(int routeId, CancellationToken ct = default);
    Task<bool> StopHasRidersAsync(int stopId, CancellationToken ct = default);

    // ---- riders
    /// <summary>Riders by route and stop with student, route and stop (read-only).</summary>
    Task<List<StudentTransport>> AssignmentsAsync(int? routeId, CancellationToken ct = default);
    Task<TransportRoute?> LockRouteAsync(int id, CancellationToken ct = default);
    Task<TransportStop?> StopAsync(int id, CancellationToken ct = default);
    Task<Vehicle?> LockVehicleAsync(int id, CancellationToken ct = default);
    /// <summary>Riders on every route of the vehicle, other than this student.</summary>
    Task<int> SeatsTakenAsync(int vehicleId, int exceptStudentId, CancellationToken ct = default);
    Task<StudentTransport?> FindAssignmentAsync(int studentId, CancellationToken ct = default);
    void AddAssignment(StudentTransport row);
    void RemoveAssignment(StudentTransport row);
    Task<int> RiderCountAsync(CancellationToken ct = default);

    // ---- fees
    /// <summary>Routes with a monthly fee above zero.</summary>
    Task<List<TransportRoute>> FeeRoutesAsync(CancellationToken ct = default);
    /// <summary>Active students riding a route.</summary>
    Task<List<int>> ActiveRidersAsync(int routeId, CancellationToken ct = default);

    // ---- boarding attendance
    /// <summary>Active riders of a route with student and stop (read-only).</summary>
    Task<List<StudentTransport>> RosterAsync(int routeId, CancellationToken ct = default);
    Task<List<TransportAttendance>> MarksAsync(DateOnly date, string trip, IReadOnlyCollection<int> studentIds, CancellationToken ct = default);
    Task<TransportAttendance?> FindMarkAsync(int studentId, DateOnly date, string trip, CancellationToken ct = default);
    void AddMark(TransportAttendance mark);

    // ---- summary
    Task<decimal> MaintenanceCostAsync(CancellationToken ct = default);
    /// <summary>Maintenance falling due on or before the day, soonest first, with the vehicle.</summary>
    Task<List<VehicleMaintenance>> MaintenanceDueByAsync(DateOnly day, CancellationToken ct = default);

    // ---- GPS tracking
    /// <summary>The tracker with this key whose vehicle is active, with the vehicle; null otherwise.</summary>
    Task<VehicleTracker?> TrackerForKeyAsync(string key, CancellationToken ct = default);
    void AddLocation(VehicleLocation location);
    /// <summary>Soft-deletes a vehicle's positions recorded before the moment.</summary>
    Task PruneLocationsAsync(int vehicleId, DateTime before, CancellationToken ct = default);
    /// <summary>Active vehicles by registration with their tracker (read-only).</summary>
    Task<List<Vehicle>> ActiveVehiclesWithTrackerAsync(CancellationToken ct = default);
    Task<List<TransportRoute>> RoutesAsync(CancellationToken ct = default);
    Task<VehicleLocation?> LastLocationAsync(int vehicleId, CancellationToken ct = default);
    /// <summary>A vehicle's positions since the moment, oldest first, at most 1000.</summary>
    Task<List<VehicleLocation>> TrailAsync(int vehicleId, DateTime since, CancellationToken ct = default);
    Task<bool> VehicleExistsAsync(int id, CancellationToken ct = default);
    /// <summary>The route with this name and its vehicle (read-only); null when none.</summary>
    Task<TransportRoute?> RouteByNameWithVehicleAsync(string name, CancellationToken ct = default);
    Task<VehicleTracker?> FindTrackerAsync(int vehicleId, CancellationToken ct = default);
    void AddTracker(VehicleTracker tracker);
    Task<List<VehicleTracker>> TrackersAsync(CancellationToken ct = default);
}
