namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>The fleet overview: riders, seat use, routes, running costs and what falls due soon.</summary>
public sealed record TransportSummaryDto(
    int Riders,
    List<TransportSummaryVehicleDto> Vehicles,
    List<TransportRouteResponseDto> Routes,
    decimal MaintenanceCost,
    List<MaintenanceDueDto> MaintenanceDue);

/// <summary>A vehicle in the summary, with whether its insurance runs out within 30 days.</summary>
public sealed record TransportSummaryVehicleDto(
    int Id, string RegNo, int Capacity, int SeatsTaken, string Status, DateOnly? InsuranceExpiry, bool InsuranceExpiring);

/// <summary>Maintenance falling due within 30 days (or already overdue).</summary>
public sealed record MaintenanceDueDto(string VehicleRegNo, string Description, DateOnly? NextDue, bool Overdue);
