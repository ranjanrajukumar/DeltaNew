namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>
/// A parent login and profile (POST creates both; PUT updates what was sent): { name, email, phone?, password, alternatePhone?,
/// occupation?, employer?, nationalId?, address?, city?, state?, pincode? }.
/// </summary>
public sealed record ParentRequestDto(
    string? Name, string? Email, string? Phone, string? Password, string? AlternatePhone, string? Occupation, string? Employer,
    string? NationalId, string? Address, string? City, string? State, string? Pincode);
