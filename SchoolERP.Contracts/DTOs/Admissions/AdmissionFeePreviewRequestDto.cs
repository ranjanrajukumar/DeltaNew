namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>{ classId, choices }: what would be billed at enrolment.</summary>
public sealed record AdmissionFeePreviewRequestDto(int? ClassId, AdmissionChoicesDto? Choices);
