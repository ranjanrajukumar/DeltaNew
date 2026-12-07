namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Someone who came to see the boarder.</summary>
public sealed record PortalVisitorDto(int Id, string VisitorName, string? Relation, string? Purpose, DateTime CheckIn, DateTime? CheckOut);
