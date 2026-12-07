namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>{ offerExpiry }: the confirm-by date; '' or null removes it.</summary>
public sealed record AdmissionOfferRequestDto(string? OfferExpiry);
