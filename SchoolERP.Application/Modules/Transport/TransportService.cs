using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Transport;

/// <summary>
/// School transport (the Node app's transport.service.js and tracking.service.js): fleet and route lists, putting students on
/// routes within each bus's capacity, monthly transport fees, boarding attendance, the fleet summary, and live GPS positions.
/// </summary>
public sealed partial class TransportService(
    ITransportRepository transport, IStudentRepository students, IFeeBilling billing, IUnitOfWork unitOfWork) : ITransportService
{
    private const int ExpiryWarningDays = 30;
    private static readonly string[] TripTypes = ["both", "pickup", "drop"];
    private static readonly TimeSpan LiveFor = TimeSpan.FromMinutes(5); // a bus silent for longer is shown offline
    private const int KeepDays = 7;
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    // ---------------------------------------------------------------- lists for the crud routes

    public async Task<List<VehicleResponseDto>> VehiclesAsync(CancellationToken ct = default)
    {
        var seats = await transport.SeatsTakenByVehicleAsync(ct);
        return (await transport.VehiclesAsync(ct)).Select(v => new VehicleResponseDto(
            v.Id, v.RegNo, v.Model, v.Capacity, v.InsuranceExpiry, v.Status, seats.GetValueOrDefault(v.Id)).WithAudit(v)).ToList();
    }

    public async Task<List<TransportStaffResponseDto>> StaffAsync(CancellationToken ct = default) =>
        (await transport.StaffWithVehicleAsync(ct)).Select(s => new TransportStaffResponseDto(
            s.Id, s.Name, s.Role, s.Phone, s.LicenseNo, s.LicenseExpiry, s.VehicleId, s.Vehicle?.RegNo).WithAudit(s)).ToList();

    public async Task<List<TransportRouteResponseDto>> RoutesAsync(CancellationToken ct = default) =>
        (await transport.RoutesWithDetailsAsync(ct)).Select(r => new TransportRouteResponseDto(
            r.Id, r.Name, r.VehicleId, r.MonthlyFee, r.Vehicle?.RegNo, r.TransportStops.Count, r.StudentTransports.Count)).ToList();

    public async Task<List<TransportStopResponseDto>> StopsAsync(CancellationToken ct = default) =>
        (await transport.StopsWithRouteAsync(ct)).Select(s => new TransportStopResponseDto(
            s.Id, s.RouteId, s.Name, s.Sequence, s.PickupTime, s.TransportRoute!.Name).WithAudit(s)).ToList();

    public async Task<List<VehicleMaintenanceResponseDto>> MaintenanceAsync(CancellationToken ct = default) =>
        (await transport.MaintenanceAsync(ct)).Select(m => new VehicleMaintenanceResponseDto(
            m.Id, m.VehicleId, m.ServiceDate, m.Description, m.Cost, m.NextDue, m.Vehicle!.RegNo).WithAudit(m)).ToList();

    /// <summary>A route or stop still used by students cannot be deleted; they would silently lose their transport.</summary>
    public async Task DeleteRouteAsync(int id, CancellationToken ct = default)
    {
        var route = await transport.FindRouteAsync(id, ct) ?? throw HttpException.NotFound("Route not found");
        if (await transport.RouteHasRidersAsync(id, ct)) throw HttpException.Conflict("Students are assigned to this route");
        transport.RemoveRoute(route);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteStopAsync(int id, CancellationToken ct = default)
    {
        var stop = await transport.FindStopAsync(id, ct) ?? throw HttpException.NotFound("Stop not found");
        if (await transport.StopHasRidersAsync(id, ct)) throw HttpException.Conflict("Students are assigned to this stop");
        transport.RemoveStop(stop);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- riders

    public async Task<List<TransportAssignmentResponseDto>> AssignmentsAsync(int? routeId, CancellationToken ct = default) =>
        (await transport.AssignmentsAsync(routeId, ct)).Select(a => new TransportAssignmentResponseDto(
            a.StudentId, $"{a.Student!.FirstName} {a.Student.LastName}", a.Student.AdmissionNo, a.RouteId, a.TransportRoute!.Name,
            a.TransportRoute.MonthlyFee, a.StopId, a.TransportStop!.Name, a.TransportStop.PickupTime, a.StartDate, a.TripType,
            a.AuthorizedPickupName, a.AuthorizedPickupPhone, a.Remarks)).ToList();

    /// <summary>Text cleaned the way ridingDetails does: trimmed, null when empty, refused when too long.</summary>
    private static string? Clean(string? value, int max, string label)
    {
        var t = (value ?? "").Trim();
        if (t.Length > max) throw HttpException.BadRequest($"{label} must be {max} characters or fewer");
        return t == "" ? null : t;
    }

    /// <summary>
    /// Puts a student on a route and stop (or moves them). The stop must belong to the route, and a route's vehicle cannot carry
    /// more students than its capacity across all the routes it serves.
    /// </summary>
    public async Task AssignStudentAsync(TransportAssignmentRequestDto request, CancellationToken ct = default)
    {
        if (request.StudentId is not { } studentId || studentId == 0 || request.RouteId is not { } routeId || routeId == 0
            || request.StopId is not { } stopId || stopId == 0)
            throw HttpException.BadRequest("Student, route and stop are required");
        var tripType = string.IsNullOrEmpty(request.TripType) ? "both" : request.TripType;
        if (!TripTypes.Contains(tripType)) throw HttpException.BadRequest("Trip type must be both, pickup or drop");
        var pickupName = Clean(request.AuthorizedPickupName, 100, "Pickup person name");
        var phone = Clean(request.AuthorizedPickupPhone, 20, "Pickup person phone");
        if (phone is not null && !Phone().IsMatch(phone)) throw HttpException.BadRequest("Pickup person phone is invalid");
        var remarks = Clean(request.Remarks, 255, "Remarks");
        var startDate = request.StartDate;

        await unitOfWork.InTransactionAsync(async () =>
        {
            var student = await students.GetAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
            if (student.Status != "active") throw HttpException.Conflict("Only active students can use transport");
            var route = await transport.LockRouteAsync(routeId, ct) ?? throw HttpException.NotFound("Route not found");
            var stop = await transport.StopAsync(stopId, ct);
            if (stop is null || stop.RouteId != route.Id) throw HttpException.BadRequest("That stop is not on the chosen route");
            if (route.VehicleId is { } vehicleId && await transport.LockVehicleAsync(vehicleId, ct) is { } vehicle
                && await transport.SeatsTakenAsync(vehicle.Id, student.Id, ct) >= vehicle.Capacity)
                throw HttpException.Conflict($"Vehicle {vehicle.RegNo} is full ({vehicle.Capacity} seats)");

            var row = await transport.FindAssignmentAsync(student.Id, ct);
            if (row is null) transport.AddAssignment(row = new StudentTransport { StudentId = student.Id });
            row.RouteId = route.Id;
            row.StopId = stop.Id;
            row.StartDate = startDate;
            row.TripType = tripType;
            row.AuthorizedPickupName = pickupName;
            row.AuthorizedPickupPhone = phone;
            row.Remarks = remarks;
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task UnassignStudentAsync(int studentId, CancellationToken ct = default)
    {
        var row = await transport.FindAssignmentAsync(studentId, ct) ?? throw HttpException.NotFound("Student is not on transport");
        transport.RemoveAssignment(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- fees

    /// <summary>
    /// Bills every assigned student their route's monthly fee for the month through the normal fee flow, so it shows up in
    /// Fees, receipts and reports. Running it twice never double-bills.
    /// </summary>
    public async Task<MonthlyFeesResultDto> GenerateFeesAsync(MonthlyFeesRequestDto request, CancellationToken ct = default)
    {
        var month = request.Month ?? "";
        if (!Month().IsMatch(month)) throw HttpException.BadRequest("month must be YYYY-MM");
        var title = $"Transport {month}";
        var dueDate = request.DueDate;
        int created = 0, skipped = 0;
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var route in await transport.FeeRoutesAsync(ct))
            {
                var riders = await transport.ActiveRidersAsync(route.Id, ct);
                if (riders.Count == 0) continue;
                var (c, s) = await billing.BillStudentsAsync(riders, title, route.MonthlyFee, dueDate, ct);
                created += c;
                skipped += s;
            }
            return true;
        }, ct);
        return new MonthlyFeesResultDto(title, created, skipped);
    }

    // ---------------------------------------------------------------- boarding attendance

    /// <summary>Riders on a route with their boarding status for one trip.</summary>
    public async Task<List<TransportRosterItemDto>> RosterAsync(string? routeId, string? date, string? trip, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(routeId) || string.IsNullOrEmpty(date) || string.IsNullOrEmpty(trip))
            throw HttpException.BadRequest("routeId, date and trip are required");
        var day = Body.AsDate(date) ?? throw HttpException.BadRequest("Invalid value in the request");
        var riders = await transport.RosterAsync(int.TryParse(routeId, out var r) ? r : -1, ct);
        var marks = (await transport.MarksAsync(day, trip, riders.Select(x => x.StudentId).ToList(), ct)).ToDictionary(m => m.StudentId, m => m.Status);
        return riders.Select(x => new TransportRosterItemDto(
            x.StudentId, $"{x.Student!.FirstName} {x.Student.LastName}", x.Student.AdmissionNo, x.TransportStop!.Name, marks.GetValueOrDefault(x.StudentId))).ToList();
    }

    public async Task SaveAttendanceAsync(TransportAttendanceRequestDto request, CancellationToken ct = default)
    {
        var trip = request.Trip;
        if (request.Date is not { } date || trip is not ("morning" or "evening")) throw HttpException.BadRequest("date and trip (morning|evening) are required");
        var records = request.Records ?? [];
        if (records.Any(r => r?.Status is not ("boarded" or "absent"))) throw HttpException.BadRequest("Status must be boarded or absent");
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var r in records)
            {
                var studentId = r!.StudentId ?? throw HttpException.BadRequest("Invalid value in the request");
                var mark = await transport.FindMarkAsync(studentId, date, trip, ct);
                if (mark is null) transport.AddMark(mark = new TransportAttendance { StudentId = studentId, Date = date, Trip = trip });
                mark.Status = r.Status!;
                await unitOfWork.SaveChangesAsync(ct);
            }
            return true;
        }, ct);
    }

    // ---------------------------------------------------------------- summary

    /// <summary>Fleet overview: seat use, running costs, and anything that expires or falls due soon.</summary>
    public async Task<TransportSummaryDto> SummaryAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        var soon = today.AddDays(ExpiryWarningDays);
        var seats = await transport.SeatsTakenByVehicleAsync(ct);
        return new TransportSummaryDto(
            Riders: await transport.RiderCountAsync(ct),
            Vehicles: (await transport.VehiclesAsync(ct)).Select(v => new TransportSummaryVehicleDto(
                v.Id, v.RegNo, v.Capacity, seats.GetValueOrDefault(v.Id), v.Status, v.InsuranceExpiry, v.InsuranceExpiry is { } e && e <= soon)).ToList(),
            Routes: await RoutesAsync(ct),
            MaintenanceCost: await transport.MaintenanceCostAsync(ct),
            MaintenanceDue: (await transport.MaintenanceDueByAsync(soon, ct)).Select(m => new MaintenanceDueDto(
                m.Vehicle!.RegNo, m.Description, m.NextDue, m.NextDue < today)).ToList());
    }

    // ---------------------------------------------------------------- GPS tracking

    public async Task<Vehicle?> VehicleForKeyAsync(string key, CancellationToken ct = default)
    {
        if (key.Length != 48) return null;
        var tracker = await transport.TrackerForKeyAsync(key, ct);
        return tracker is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(tracker.ApiKey), Encoding.UTF8.GetBytes(key))
            ? tracker.Vehicle
            : null;
    }

    /// <summary>Stores one position and drops positions older than a week.</summary>
    public async Task RecordLocationAsync(Vehicle vehicle, VehicleLocationRequestDto request, CancellationToken ct = default)
    {
        var latitude = request.Latitude ?? double.NaN;
        var longitude = request.Longitude ?? double.NaN;
        var speed = request.Speed;
        var now = DateTime.UtcNow;
        DateTime at = now;
        if (!string.IsNullOrEmpty(request.Time))
            at = DateTime.TryParse(request.Time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t)
                ? t : DateTime.MaxValue;
        if (!double.IsFinite(latitude) || latitude < -90 || latitude > 90) throw HttpException.BadRequest("latitude must be between -90 and 90");
        if (!double.IsFinite(longitude) || longitude < -180 || longitude > 180) throw HttpException.BadRequest("longitude must be between -180 and 180");
        if (speed is { } s && (!double.IsFinite(s) || s < 0 || s > 300)) throw HttpException.BadRequest("speed must be km/h between 0 and 300");
        if (at > now + ClockSkew) throw HttpException.BadRequest("time is invalid or in the future");

        transport.AddLocation(new VehicleLocation
        {
            VehicleId = vehicle.Id, Latitude = (decimal)latitude, Longitude = (decimal)longitude, Speed = speed is { } sp ? (decimal)sp : null, RecordedAt = at,
        });
        await unitOfWork.SaveChangesAsync(ct);
        await transport.PruneLocationsAsync(vehicle.Id, now.AddDays(-KeepDays), ct);
    }

    private static VehiclePositionDto Point(VehicleLocation l) =>
        new((double)l.Latitude, (double)l.Longitude, l.Speed is { } s ? (double)s : null, l.RecordedAt);

    /// <summary>Every active vehicle with its last known position.</summary>
    public async Task<List<LiveVehicleDto>> LiveFleetAsync(CancellationToken ct = default)
    {
        var routes = await transport.RoutesAsync(ct);
        var rows = new List<LiveVehicleDto>();
        foreach (var v in await transport.ActiveVehiclesWithTrackerAsync(ct))
        {
            var last = await transport.LastLocationAsync(v.Id, ct);
            rows.Add(new LiveVehicleDto(
                v.Id, v.RegNo, v.Model, routes.Where(r => r.VehicleId == v.Id).Select(r => r.Name).ToList(), v.VehicleTracker is not null,
                last is null ? null : Point(last), last is not null && DateTime.UtcNow - last.RecordedAt < LiveFor));
        }
        return rows;
    }

    /// <summary>Where a bus has been over the last hours (1-24, default 2), oldest first.</summary>
    public async Task<List<VehiclePositionDto>> TrailAsync(int vehicleId, string? hours, CancellationToken ct = default)
    {
        var h = double.TryParse(hours, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d != 0 && !double.IsNaN(d) ? d : 2;
        var since = DateTime.UtcNow.AddHours(-Math.Min(Math.Max(h, 1), 24));
        return (await transport.TrailAsync(vehicleId, since, ct)).Select(Point).ToList();
    }

    /// <summary>Creates the GPS key for a vehicle, or replaces it (the old unit stops working at once).</summary>
    public async Task<ApiKeyResponseDto> IssueTrackerKeyAsync(int vehicleId, CancellationToken ct = default)
    {
        if (!await transport.VehicleExistsAsync(vehicleId, ct)) throw HttpException.NotFound("Vehicle not found");
        var apiKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var tracker = await transport.FindTrackerAsync(vehicleId, ct);
        if (tracker is null) transport.AddTracker(new VehicleTracker { VehicleId = vehicleId, ApiKey = apiKey });
        else tracker.ApiKey = apiKey;
        await unitOfWork.SaveChangesAsync(ct);
        return new ApiKeyResponseDto(apiKey);
    }

    public async Task<Dictionary<string, string>> TrackerKeysAsync(CancellationToken ct = default) =>
        (await transport.TrackersAsync(ct)).ToDictionary(t => t.VehicleId.ToString(CultureInfo.InvariantCulture), t => t.ApiKey);

    /// <summary>The last position of the bus a route uses (the parent portal's bus tracker); null without a vehicle or GPS reading.</summary>
    public async Task<RouteBusDto?> RouteBusAsync(string routeName, CancellationToken ct = default)
    {
        var route = await transport.RouteByNameWithVehicleAsync(routeName, ct);
        if (route?.VehicleId is not { } vehicleId || route.Vehicle is null) return null;
        var last = await transport.LastLocationAsync(vehicleId, ct);
        if (last is null) return null;
        var p = Point(last);
        return new RouteBusDto(route.Vehicle.RegNo, p.Latitude, p.Longitude, p.Speed, p.RecordedAt, DateTime.UtcNow - last.RecordedAt < LiveFor);
    }

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex Month();
}
