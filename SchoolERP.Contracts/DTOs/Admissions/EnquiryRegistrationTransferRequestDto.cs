namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>The enquiry rows selected for a bulk move into student registration.</summary>
public sealed record EnquiryRegistrationTransferRequestDto(List<int>? Ids);
