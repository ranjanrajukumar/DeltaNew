namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A driver or attendant (create or partial update).</summary>
public sealed record TransportStaffRequestDto(string? Name, string? Role, string? Phone, string? LicenseNo, DateOnly? LicenseExpiry, int? VehicleId);
