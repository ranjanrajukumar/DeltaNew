namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A vehicle (create or partial update).</summary>
public sealed record VehicleRequestDto(string? RegNo, string? Model, int? Capacity, DateOnly? InsuranceExpiry, string? Status);
