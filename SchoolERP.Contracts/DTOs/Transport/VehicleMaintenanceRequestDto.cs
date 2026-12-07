namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A service record for a vehicle (create or partial update).</summary>
public sealed record VehicleMaintenanceRequestDto(int? VehicleId, DateOnly? ServiceDate, string? Description, decimal? Cost, DateOnly? NextDue);
