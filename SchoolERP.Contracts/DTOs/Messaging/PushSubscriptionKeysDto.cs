namespace SchoolERP.Contracts.DTOs.Messaging;

/// <summary>The keys of a browser PushSubscription.</summary>
public sealed record PushSubscriptionKeysDto(string? P256dh, string? Auth);
