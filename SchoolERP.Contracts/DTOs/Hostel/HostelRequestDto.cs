namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A hostel (create or partial update); type is boys, girls or mixed.</summary>
public sealed record HostelRequestDto(string? Name, string? Type, string? WardenName, string? WardenPhone, string? Address);
