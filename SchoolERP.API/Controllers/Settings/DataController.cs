using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.API.Controllers;

/// <summary>/api/data: CSV exports, custom reports, backup and restore (settings/data.routes.js; admin).</summary>
[ApiController]
[Route("api/data")]
[RequireRole("admin")]
public sealed class DataController(IDataToolsService data, IDataImportService imports) : ControllerBase
{
    private const int RestoreLimit = 200 * 1024 * 1024;
    private const int ImportLimit = 5 * 1024 * 1024;

    private ContentResult Csv(string name, string body)
    {
        Response.Headers.ContentDisposition = $"attachment; filename=\"{name}\"";
        Response.Headers.CacheControl = "no-store";
        return Content(body, "text/csv; charset=utf-8");
    }

    [HttpGet("datasets")]
    public IActionResult Datasets() => Ok(data.DatasetColumns());

    /// <summary>{ dataset, columns, filters, sortBy, sortDir } → { columns, total, truncated, rows }</summary>
    [HttpPost("report")]
    public async Task<IActionResult> Report([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DataReportRequestDto? request, CancellationToken ct) =>
        Ok(await data.RunReportAsync(request.OrEmpty(), ct));

    [HttpPost("report/csv")]
    public async Task<IActionResult> ReportCsv([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DataReportRequestDto? request, CancellationToken ct) =>
        Csv($"report-{Clock.TodayText()}.csv", await data.ReportCsvAsync(request.OrEmpty(), ct));

    [HttpGet("exports")]
    public IActionResult Exports() => Ok(data.ExportList());

    [HttpGet("export/{dataset}")]
    public async Task<IActionResult> Export(string dataset, CancellationToken ct) =>
        Csv($"{dataset}-{Clock.TodayText()}.csv", await data.ExportCsvAsync(dataset, ct));

    // Bulk loading from spreadsheets. The file is the plain-text body; the audit log records { kind, bytes }, not the file.
    // Everything is checked first and imported all-or-nothing.

    [HttpGet("import/datasets")]
    public async Task<IActionResult> ImportDatasets(CancellationToken ct) => Ok(await imports.ImporterListAsync(ct));

    [HttpGet("import/{kind}/template")]
    public IActionResult ImportTemplate(string kind) => Csv($"{kind}-template.csv", imports.TemplateCsv(kind));

    private async Task<string> ImportTextAsync(string kind, CancellationToken ct)
    {
        var bytes = await Request.ReadBodyAsync(ImportLimit, ct);
        var text = Encoding.UTF8.GetString(bytes);
        HttpContext.AuditAs(new { kind, bytes = text.Length });
        return text;
    }

    [HttpPost("import/{kind}/preview")]
    public async Task<IActionResult> ImportPreview(string kind, CancellationToken ct) =>
        Ok(await imports.PreviewAsync(kind, await ImportTextAsync(kind, ct), ct));

    [HttpPost("import/{kind}")]
    public async Task<IActionResult> Import(string kind, CancellationToken ct) =>
        Ok(await imports.RunAsync(kind, await ImportTextAsync(kind, ct), ct));

    [HttpGet("backup/summary")]
    public async Task<IActionResult> BackupSummary(CancellationToken ct) => Ok(await data.BackupSummaryAsync(ct));

    [HttpGet("backup")]
    public async Task<IActionResult> Backup(CancellationToken ct)
    {
        var json = await data.CreateBackupAsync(ct);
        Response.Headers.ContentDisposition = $"attachment; filename=\"school-erp-backup-{Clock.TodayText()}.json\"";
        Response.Headers.CacheControl = "no-store";
        return Content(json, "application/json; charset=utf-8");
    }

    /// <summary>POST /api/data/restore?confirm=RESTORE with the backup file as the plain-text body. Replaces every table.</summary>
    [HttpPost("restore")]
    [RequestSizeLimit(RestoreLimit)]
    public async Task<IActionResult> Restore([FromQuery] string? confirm, CancellationToken ct)
    {
        if (confirm != "RESTORE") throw HttpException.BadRequest("Type RESTORE to confirm");
        var bytes = await Request.ReadBodyAsync(RestoreLimit, ct);
        HttpContext.AuditAs(new { bytes = bytes.Length });
        return Ok(await data.RestoreBackupAsync(Encoding.UTF8.GetString(bytes), ct));
    }
}
