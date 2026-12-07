using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>School transport (the Node app's transport.service.js and tracking.service.js).</summary>
public interface ITransportService
{
    Task<List<VehicleResponseDto>> VehiclesAsync(CancellationToken ct = default);
    Task<List<TransportStaffResponseDto>> StaffAsync(CancellationToken ct = default);
    Task<List<TransportRouteResponseDto>> RoutesAsync(CancellationToken ct = default);
    Task<List<TransportStopResponseDto>> StopsAsync(CancellationToken ct = default);
    Task<List<VehicleMaintenanceResponseDto>> MaintenanceAsync(CancellationToken ct = default);
    Task DeleteRouteAsync(int id, CancellationToken ct = default);
    Task DeleteStopAsync(int id, CancellationToken ct = default);

    Task<List<TransportAssignmentResponseDto>> AssignmentsAsync(int? routeId, CancellationToken ct = default);
    /// <summary>Puts a student on a route and stop (or moves them).</summary>
    Task AssignStudentAsync(TransportAssignmentRequestDto request, CancellationToken ct = default);
    Task UnassignStudentAsync(int studentId, CancellationToken ct = default);

    /// <summary>{ month: "YYYY-MM", dueDate? }: bills every active rider their route's monthly fee.</summary>
    Task<MonthlyFeesResultDto> GenerateFeesAsync(MonthlyFeesRequestDto request, CancellationToken ct = default);

    Task<List<TransportRosterItemDto>> RosterAsync(string? routeId, string? date, string? trip, CancellationToken ct = default);
    /// <summary>{ date, trip: morning|evening, records: [{ studentId, status: boarded|absent }] }</summary>
    Task SaveAttendanceAsync(TransportAttendanceRequestDto request, CancellationToken ct = default);

    Task<TransportSummaryDto> SummaryAsync(CancellationToken ct = default);

    // GPS tracking
    /// <summary>The active vehicle whose GPS unit owns this key; null for an unknown key.</summary>
    Task<Vehicle?> VehicleForKeyAsync(string key, CancellationToken ct = default);
    /// <summary>{ latitude, longitude, speed?, time? }</summary>
    Task RecordLocationAsync(Vehicle vehicle, VehicleLocationRequestDto request, CancellationToken ct = default);
    Task<List<LiveVehicleDto>> LiveFleetAsync(CancellationToken ct = default);
    Task<List<VehiclePositionDto>> TrailAsync(int vehicleId, string? hours, CancellationToken ct = default);
    Task<ApiKeyResponseDto> IssueTrackerKeyAsync(int vehicleId, CancellationToken ct = default);
    Task<Dictionary<string, string>> TrackerKeysAsync(CancellationToken ct = default);

    /// <summary>The last position of the bus a route uses, or null when it has no vehicle or no GPS reading yet.</summary>
    Task<RouteBusDto?> RouteBusAsync(string routeName, CancellationToken ct = default);
}
