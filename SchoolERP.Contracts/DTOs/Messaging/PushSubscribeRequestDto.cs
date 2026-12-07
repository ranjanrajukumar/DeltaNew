using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Messaging;

/// <summary>POST /api/push/subscribe: the browser's PushSubscription (expirationTime is not used).</summary>
public sealed record PushSubscribeRequestDto(string? Endpoint, PushSubscriptionKeysDto? Keys);
