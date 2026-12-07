namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Something the school sent about the child.</summary>
public sealed record PortalMessageDto(int Id, string Kind, string Channel, string? Subject, string Body, DateTime SentAt);
