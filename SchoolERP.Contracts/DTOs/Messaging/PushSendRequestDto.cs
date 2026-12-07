using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Messaging;

/// <summary>POST /api/push/send: audience is staff, parents, students or everyone; url is a page of this site.</summary>
public sealed record PushSendRequestDto(string? Audience, string? Title, string? Body, string? Url);
