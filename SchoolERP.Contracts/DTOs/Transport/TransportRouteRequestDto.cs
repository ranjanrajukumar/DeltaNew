namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A route (create or partial update).</summary>
public sealed record TransportRouteRequestDto(string? Name, int? VehicleId, decimal? MonthlyFee);
