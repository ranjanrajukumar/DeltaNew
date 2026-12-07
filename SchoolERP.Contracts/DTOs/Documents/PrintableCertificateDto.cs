namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>Everything needed to print an issued certificate; details are the facts frozen at issue time.</summary>
public sealed record PrintableCertificateDto(
    string School, SchoolInfoDto SchoolInfo, string Type, string? Title, string? CertificateNo, DateOnly? IssuedOn, string? Remarks, object? Details);
