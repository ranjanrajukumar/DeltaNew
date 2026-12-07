namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>A handler's reply: { status?, priority? (admin only), response? }.</summary>
public sealed record FeedbackRespondRequestDto(string? Status, string? Priority, string? Response);
