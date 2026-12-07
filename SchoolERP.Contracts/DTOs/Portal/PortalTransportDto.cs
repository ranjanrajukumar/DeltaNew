namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>The child's bus route, stop and pickup details.</summary>
public sealed record PortalTransportDto(
    string? Route, string? Stop, string? PickupTime, decimal? MonthlyFee, string TripType, DateOnly? StartDate, string? AuthorizedPickupName, string? AuthorizedPickupPhone);
