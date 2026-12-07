namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>An active vehicle with its last known GPS position; live = it reported in the last 5 minutes.</summary>
public sealed record LiveVehicleDto(int VehicleId, string RegNo, string? Model, List<string> Routes, bool HasTracker, VehiclePositionDto? Position, bool Live);

/// <summary>One GPS position: degrees, km/h, and when it was taken.</summary>
public sealed record VehiclePositionDto(double Latitude, double Longitude, double? Speed, DateTime RecordedAt);
