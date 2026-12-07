namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>A certificate request with its student.</summary>
public sealed record DocumentResponseDto(
    int Id, int StudentId, string Type, string? TypeLabel, string? Purpose, string Status, string? CertificateNo, DateOnly? IssuedOn, string? Remarks,
    DateTime CreatedAt, string? AppliedBy, string? DecidedByName, DateTime? DecidedOn, string? StudentName, string? AdmissionNo);
