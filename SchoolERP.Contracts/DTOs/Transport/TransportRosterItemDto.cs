namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A rider on the boarding roster with this trip's mark (null = not marked yet).</summary>
public sealed record TransportRosterItemDto(int StudentId, string Name, string AdmissionNo, string StopName, string? Status);
