namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>A campus (POST and PUT /api/branches). A field left out (or null) is not changed; blank text clears it.</summary>
public sealed record BranchRequestDto(string? Name, string? Code, string? Address, string? Phone, string? Incharge);
