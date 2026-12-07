using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ status }: the applicant's next status.</summary>
public sealed record ApplicantStatusRequestDto(string? Status);
