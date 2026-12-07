namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>The ID card design (colours, what is shown) for student and staff cards; also the PUT body (missing parts keep the default).</summary>
public sealed record IdCardDesignDto(
    string? HeaderColor, string? AccentColor, bool? ShowLogo, bool? ShowAcademicYear, string? FooterText, string? SignatureLabel,
    IdCardPartDto? Student, IdCardPartDto? Staff);
