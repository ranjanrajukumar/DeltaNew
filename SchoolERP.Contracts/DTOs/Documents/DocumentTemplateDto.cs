namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>One certificate type's wording (custom or the built-in default).</summary>
public sealed record DocumentTemplateDto(string Type, bool Custom, string Body, string DefaultBody, string? UpdatedByName, DateTime? UpdatedAt);
