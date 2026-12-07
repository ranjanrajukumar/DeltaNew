namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A boarder on the night roll call with the date's mark (null = not marked yet).</summary>
public sealed record HostelRosterItemDto(int StudentId, string Name, string AdmissionNo, string RoomNo, string? Status);
