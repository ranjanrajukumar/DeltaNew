namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>The child's library card.</summary>
public sealed record PortalLibraryCardDto(string CardNo, DateOnly MemberSince, DateOnly? ValidUntil, int MaxBooks, string Status);
