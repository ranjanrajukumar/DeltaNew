namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>The child's library card (null without one) and up to 100 loans, latest first.</summary>
public sealed record PortalLibraryDto(PortalLibraryCardDto? Card, List<PortalLoanDto> Loans);
