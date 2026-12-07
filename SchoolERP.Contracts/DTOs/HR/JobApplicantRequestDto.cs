using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>An applicant for an open job opening.</summary>
public sealed record JobApplicantRequestDto(
    int? OpeningId,
    string? Name,
    string? Email,
    string? Phone,
    string? Qualification,
    string? Notes);
