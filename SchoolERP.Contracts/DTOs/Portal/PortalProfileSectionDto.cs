namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>One section of the profile: [label, value] rows that have a value.</summary>
public sealed record PortalProfileSectionDto(string Title, List<object?[]> Rows);
