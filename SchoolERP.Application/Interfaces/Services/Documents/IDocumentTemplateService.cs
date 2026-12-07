using SchoolERP.Contracts.DTOs.Documents;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Certificate wording (templates.service.js): a custom body per certificate type, with {{placeholders}}.</summary>
public interface IDocumentTemplateService
{
    Task<DocumentTemplatesDto> ListAsync(CancellationToken ct = default);
    Task SaveAsync(string type, string? body, CancellationToken ct = default);
    Task ResetAsync(string type, CancellationToken ct = default);

    /// <summary>The custom wording for a type, if any; it is frozen into the snapshot when a certificate is issued.</summary>
    Task<string?> CustomBodyAsync(string type, CancellationToken ct = default);
}
