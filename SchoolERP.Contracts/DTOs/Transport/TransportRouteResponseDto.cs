namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A route with its vehicle registration and how many stops and riders it has.</summary>
public sealed record TransportRouteResponseDto(int Id, string Name, int? VehicleId, decimal MonthlyFee, string? VehicleRegNo, int StopCount, int StudentCount);
