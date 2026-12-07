using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Messaging;

/// <summary>POST /api/push/unsubscribe.</summary>
public sealed record PushUnsubscribeRequestDto(string? Endpoint);
