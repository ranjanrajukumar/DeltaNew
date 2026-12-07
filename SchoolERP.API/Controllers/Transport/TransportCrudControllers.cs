using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace SchoolERP.API.Controllers;

// The fleet tables of /api/transport (transport.routes.js crudRouter): every staff role reads, only an admin changes.
// A teacher reaches only routes and stops here (ApiAccessMiddleware), for bus attendance.

/// <summary>/api/transport/vehicles: regNo, model, capacity, insuranceExpiry, status; the list adds seatsTaken.</summary>
[Route("api/transport/vehicles")]
public sealed class TransportVehiclesController(ICrudService<Vehicle> crud, ITransportService transport) : CrudController<Vehicle, VehicleRequestDto>(crud)
{
    protected override string[] Fields => ["regNo", "model", "capacity", "insuranceExpiry", "status"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await transport.VehiclesAsync(ct);
}

/// <summary>/api/transport/staff: drivers and attendants; the list adds vehicleRegNo.</summary>
[Route("api/transport/staff")]
public sealed class TransportStaffController(ICrudService<TransportStaff> crud, ITransportService transport)
    : CrudController<TransportStaff, TransportStaffRequestDto>(crud)
{
    protected override string[] Fields => ["name", "role", "phone", "licenseNo", "licenseExpiry", "vehicleId"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await transport.StaffAsync(ct);
}

/// <summary>/api/transport/routes: the list adds the vehicle, stop and rider counts; a route with riders cannot be deleted.</summary>
[Route("api/transport/routes")]
public sealed class TransportRoutesController(ICrudService<TransportRoute> crud, ITransportService transport)
    : CrudController<TransportRoute, TransportRouteRequestDto>(crud)
{
    protected override string[] Fields => ["name", "vehicleId", "monthlyFee"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await transport.RoutesAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => transport.DeleteRouteAsync(id, ct);
}

/// <summary>/api/transport/stops: the list adds routeName; a stop with riders cannot be deleted.</summary>
[Route("api/transport/stops")]
public sealed class TransportStopsController(ICrudService<TransportStop> crud, ITransportService transport)
    : CrudController<TransportStop, TransportStopRequestDto>(crud)
{
    protected override string[] Fields => ["routeId", "name", "sequence", "pickupTime"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await transport.StopsAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => transport.DeleteStopAsync(id, ct);
}

/// <summary>/api/transport/maintenance: service records, latest first; the list adds vehicleRegNo.</summary>
[Route("api/transport/maintenance")]
public sealed class TransportMaintenanceController(ICrudService<VehicleMaintenance> crud, ITransportService transport)
    : CrudController<VehicleMaintenance, VehicleMaintenanceRequestDto>(crud)
{
    protected override string[] Fields => ["vehicleId", "serviceDate", "description", "cost", "nextDue"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await transport.MaintenanceAsync(ct);
}
