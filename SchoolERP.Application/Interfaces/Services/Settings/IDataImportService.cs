using System.Text.Json.Nodes;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Bulk loading from spreadsheets, one kind of data at a time (the Node app's settings/importers.js).</summary>
public interface IDataImportService
{
    /// <summary>[{ key, label, note, link, order, columns, count }] in the order a school should import them.</summary>
    Task<List<JsonObject>> ImporterListAsync(CancellationToken ct = default);

    /// <summary>A CSV template with the expected columns and one example row.</summary>
    string TemplateCsv(string kind);

    /// <summary>Checks a file without writing: { total, newCount, existingCount, errorCount, rows }.</summary>
    Task<JsonObject> PreviewAsync(string kind, string text, CancellationToken ct = default);

    /// <summary>Imports every new row or none: { imported, skipped }.</summary>
    Task<JsonObject> RunAsync(string kind, string text, CancellationToken ct = default);
}
