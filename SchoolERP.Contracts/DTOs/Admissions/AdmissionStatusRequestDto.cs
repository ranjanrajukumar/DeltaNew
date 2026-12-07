namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>{ status: applied|approved|waitlisted|rejected|enquiry }</summary>
public sealed record AdmissionStatusRequestDto(string? Status);
