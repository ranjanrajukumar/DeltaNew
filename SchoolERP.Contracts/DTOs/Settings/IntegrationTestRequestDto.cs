namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>POST /api/integrations/test: { channel: email | sms, to }.</summary>
public sealed record IntegrationTestRequestDto(string? Channel, string? To);
