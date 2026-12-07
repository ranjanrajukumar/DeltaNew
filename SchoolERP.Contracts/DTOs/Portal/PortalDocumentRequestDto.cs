namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>{ type: bonafide|transfer|character|fee, purpose? }: a certificate request for the child.</summary>
public sealed record PortalDocumentRequestDto(string? Type, string? Purpose);
