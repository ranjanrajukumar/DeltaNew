namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>
/// POST /api/masters/types { label, documents? } and PUT /api/masters/types/:id { label?, sortOrder? }.
/// A field left out (or null) is not changed. Whether a list is a document list is fixed when it is created.
/// </summary>
public sealed record MasterTypeRequestDto(string? Label, bool? Documents, double? SortOrder);
