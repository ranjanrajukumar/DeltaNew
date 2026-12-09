using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// CSV exports, run-on-demand custom reports, and whole-database backup and restore (the Node app's settings/data.service.js).
/// The report designer runs its saved reports through <see cref="RunReportAsync"/> too.
/// </summary>
public interface IDataToolsService
{
    /// <summary>[{ key, label }]</summary>
    List<JsonObject> ExportList();

    /// <summary>The dataset as CSV text (with a BOM so Excel reads UTF-8).</summary>
    Task<string> ExportCsvAsync(string dataset, CancellationToken ct = default);

    /// <summary>[{ key, label, columns: [key] }]</summary>
    List<JsonObject> DatasetColumns();

    /// <summary>Refuses a report request that names an unknown dataset, column, filter or sort (400).</summary>
    void CheckReportRequest(DataReportRequestDto request);

    /// <summary>{ columns, total, truncated, rows }</summary>
    Task<JsonObject> RunReportAsync(DataReportRequestDto request, CancellationToken ct = default);

    Task<string> ReportCsvAsync(DataReportRequestDto request, CancellationToken ct = default);

    /// <summary>{ tables, rows, counts: { table: n } }</summary>
    Task<JsonObject> BackupSummaryAsync(CancellationToken ct = default);

    /// <summary>{ format, version, createdAt, tables, files: { lms } } as JSON text.</summary>
    Task<string> CreateBackupAsync(CancellationToken ct = default);

    /// <summary>Replaces ALL data with the backup; returns { tables, rows, backupCreatedAt }.</summary>
    Task<JsonObject> RestoreBackupAsync(string text, CancellationToken ct = default);
}
