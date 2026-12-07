namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A stop on a route (create or partial update); pickupTime is HH:mm text.</summary>
public sealed record TransportStopRequestDto(int? RouteId, string? Name, int? Sequence, string? PickupTime);
