namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>
/// POST /api/masters { type, name, required? } and PUT /api/masters/:id { name?, active?, required?, sortOrder? }.
/// A field left out (or null) is not changed.
/// </summary>
public sealed record MasterItemRequestDto(string? Type, string? Name, bool? Active, bool? Required, double? SortOrder);
