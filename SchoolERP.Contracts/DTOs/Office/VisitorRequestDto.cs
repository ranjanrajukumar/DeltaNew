namespace SchoolERP.Contracts.DTOs.Office;

/// <summary>POST /api/visitors { visitorName, purpose, phone?, organisation?, whomToMeet?, idProof?, badgeNo?, note? }.</summary>
public sealed record VisitorRequestDto(
    string? VisitorName, string? Purpose, string? Phone, string? Organisation, string? WhomToMeet, string? IdProof, string? BadgeNo, string? Note);
