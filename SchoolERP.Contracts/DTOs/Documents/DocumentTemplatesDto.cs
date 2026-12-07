namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>The placeholders a template may use and the wording of each certificate type.</summary>
public sealed record DocumentTemplatesDto(object Placeholders, List<DocumentTemplateDto> Templates);
