namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The completion certificate of a course that offers one (earned once every lesson is complete).</summary>
public sealed record LmsCertificateDto(bool Earned, string? IssuedOn, string StudentName, string AdmissionNo, string? SchoolName);
