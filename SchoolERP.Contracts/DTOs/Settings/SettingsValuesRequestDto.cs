using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>PUT /api/settings and PUT /api/settings/profile: { values: { "library.loanDays": 21, ... } }.</summary>
public sealed record SettingsValuesRequestDto(JsonObject? Values);
