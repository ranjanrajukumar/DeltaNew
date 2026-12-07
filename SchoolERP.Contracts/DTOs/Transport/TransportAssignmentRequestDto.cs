namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>Puts a student on a route and stop (or moves them); tripType is both, pickup or drop.</summary>
public sealed record TransportAssignmentRequestDto(
    int? StudentId,
    int? RouteId,
    int? StopId,
    DateOnly? StartDate,
    string? TripType,
    string? AuthorizedPickupName,
    string? AuthorizedPickupPhone,
    string? Remarks);
