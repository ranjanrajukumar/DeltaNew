using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A driver or attendant row plus the registration of their vehicle.</summary>
public sealed record TransportStaffResponseDto(
    int Id, string Name, string Role, string? Phone, string? LicenseNo, DateOnly? LicenseExpiry, int? VehicleId, string? VehicleRegNo) : AuditedRowDto;
