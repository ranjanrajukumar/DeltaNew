namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>Checks a visitor in to see a boarder.</summary>
public sealed record HostelVisitorRequestDto(int? StudentId, string? VisitorName, string? Relation, string? Phone, string? Purpose);
