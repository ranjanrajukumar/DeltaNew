namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>POST /api/settings/reset: { key }.</summary>
public sealed record SettingKeyRequestDto(string? Key);
