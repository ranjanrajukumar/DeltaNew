namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A parent profile with its login email and linked children.</summary>
public sealed record ParentResponseDto(
    int Id, string Name, string? Phone, string? AlternatePhone, string? Occupation, string? Employer, string? NationalId, string? Address,
    string? City, string? State, string? Pincode, string Email, List<ParentChildDto> Children);
