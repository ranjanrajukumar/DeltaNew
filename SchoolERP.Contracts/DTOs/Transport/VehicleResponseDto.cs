using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A vehicle row plus seatsTaken (riders on every route it serves).</summary>
public sealed record VehicleResponseDto(int Id, string RegNo, string? Model, int Capacity, DateOnly? InsuranceExpiry, string Status, int SeatsTaken)
    : AuditedRowDto;
