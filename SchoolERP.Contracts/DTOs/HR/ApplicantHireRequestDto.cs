using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ staffNo?, joinDate? }: hiring an offered applicant (blank staffNo = next number, blank joinDate = today).</summary>
public sealed record ApplicantHireRequestDto(string? StaffNo, DateOnly? JoinDate);
