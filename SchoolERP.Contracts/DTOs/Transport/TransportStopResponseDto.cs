using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A stop row plus its route name.</summary>
public sealed record TransportStopResponseDto(int Id, int RouteId, string Name, int Sequence, string? PickupTime, string RouteName) : AuditedRowDto;
