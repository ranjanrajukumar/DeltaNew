namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>Where a route's bus was last seen; live = it reported within the last five minutes.</summary>
public sealed record RouteBusDto(string RegNo, double Latitude, double Longitude, double? Speed, DateTime RecordedAt, bool Live);
