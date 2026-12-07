using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A service record plus the vehicle registration.</summary>
public sealed record VehicleMaintenanceResponseDto(
    int Id, int VehicleId, DateOnly ServiceDate, string Description, decimal Cost, DateOnly? NextDue, string VehicleRegNo) : AuditedRowDto;
