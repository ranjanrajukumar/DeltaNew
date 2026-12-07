namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>One GPS position from a bus's tracker: latitude, longitude, speed (km/h) and the time it was taken (default now).</summary>
public sealed record VehicleLocationRequestDto(double? Latitude, double? Longitude, double? Speed, string? Time);
