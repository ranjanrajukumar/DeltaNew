using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Lms;
using SchoolERP.Application.Modules.Reports;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.Application.Modules.Settings;

/// <summary>CSV exports, custom reports, and whole-database backup and restore (the Node app's settings/data.service.js).</summary>
public sealed partial class DataToolsService(IReportQueryRepository queries, IBackupRepository backups, LmsFileStore lmsFiles) : IDataToolsService
{
    private const string Format = "school-erp-backup";
    private const int Version = 2;
    private static readonly string[] LmsFileTables = ["lms_lessons", "lms_lesson_parts", "lms_materials", "lms_submissions"];

    [GeneratedRegex("^[a-f0-9]{64}$")]
    private static partial Regex LmsKey();

    [GeneratedRegex("^(?:[A-Za-z0-9+/]{4})*(?:[A-Za-z0-9+/]{2}==|[A-Za-z0-9+/]{3}=)?$")]
    private static partial Regex Base64();

    /* ---------- Exports ---------- */

    public List<JsonObject> ExportList() =>
        ReportDatasets.All.Select(d => new JsonObject { ["key"] = d.Key, ["label"] = d.Label }).ToList();

    public async Task<string> ExportCsvAsync(string dataset, CancellationToken ct = default)
    {
        var source = ReportDatasets.Find(dataset) ?? throw HttpException.BadRequest("Unknown dataset");
        var rows = await queries.DatasetRowsAsync(source.Key, ct);
        return CsvText.Write(source.Columns.Select(c => new CsvText.Column(c, c)).ToList(), rows);
    }

    /* ---------- Custom reports ---------- */

    public List<JsonObject> DatasetColumns() => ReportDatasets.All.Select(d => new JsonObject
    {
        ["key"] = d.Key,
        ["label"] = d.Label,
        ["columns"] = new JsonArray(d.Columns.Select(c => (JsonNode?)JsonValue.Create(c)).ToArray()),
    }).ToList();

    private static ReportDatasets.Request ToRequest(DataReportRequestDto dto) => new(
        dto.Dataset,
        dto.Columns,
        (dto.Filters ?? []).Select(f => new ReportDatasets.Filter(f.Column, f.Op, f.Value?.DeepClone())).ToList(),
        string.IsNullOrEmpty(dto.SortBy) ? null : dto.SortBy,
        dto.SortDir);

    public void CheckReportRequest(DataReportRequestDto request) => ReportDatasets.Check(ToRequest(request));

    public async Task<JsonObject> RunReportAsync(DataReportRequestDto request, CancellationToken ct = default) =>
        ReportDatasets.ResultJson(await ReportDatasets.RunAsync(queries, ToRequest(request), ct));

    public async Task<string> ReportCsvAsync(DataReportRequestDto request, CancellationToken ct = default) =>
        ReportDatasets.Csv(await ReportDatasets.RunAsync(queries, ToRequest(request), ct));

    /* ---------- Backup and restore ---------- */

    public async Task<JsonObject> BackupSummaryAsync(CancellationToken ct = default)
    {
        var counts = await backups.CountRowsAsync(ct);
        var byTable = new JsonObject();
        foreach (var (table, n) in counts) byTable[table] = n;
        return new JsonObject { ["tables"] = counts.Count, ["rows"] = counts.Values.Sum(), ["counts"] = byTable };
    }

    public async Task<string> CreateBackupAsync(CancellationToken ct = default)
    {
        var data = new JsonObject();
        var lms = new JsonObject();
        foreach (var table in backups.Tables())
        {
            var rows = await backups.ReadTableAsync(table, ct);
            if (LmsFileTables.Contains(table))
                foreach (var row in rows)
                    if (row["attachment_key"] is JsonValue v && v.GetValueKind() == JsonValueKind.String && v.GetValue<string>() is { Length: > 0 } key)
                        lms[key] = Convert.ToBase64String(await lmsFiles.GetAsync(key, ct));
            data[table] = new JsonArray(rows.Select(r => (JsonNode?)r).ToArray());
        }
        var backup = new JsonObject
        {
            ["format"] = Format,
            ["version"] = Version,
            ["createdAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            ["tables"] = data,
            ["files"] = new JsonObject { ["lms"] = lms },
        };
        return backup.ToJsonString();
    }

    public async Task<JsonObject> RestoreBackupAsync(string text, CancellationToken ct = default)
    {
        JsonObject? backup;
        try
        {
            backup = JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            throw HttpException.BadRequest("That is not a valid backup file");
        }
        var version = backup?["version"] is JsonValue vv && vv.GetValueKind() == JsonValueKind.Number ? vv.GetValue<double>() : double.NaN;
        if (backup is null || (backup["format"] as JsonValue)?.ToString() != Format || version is not (1 or Version)
            || backup["tables"] is not JsonObject tablesJson)
            throw HttpException.BadRequest("That is not a School ERP backup file");

        var known = backups.Tables().ToHashSet();
        var tables = new Dictionary<string, List<JsonObject>>();
        foreach (var (table, node) in tablesJson)
        {
            if (!known.Contains(table)) throw HttpException.BadRequest($"The backup contains a table this system does not have: {table}");
            if (node is not JsonArray array || array.Any(r => r is not JsonObject)) throw HttpException.BadRequest($"Table {table} is damaged");
            var rows = array.Select(r => (JsonObject)r!).ToList();
            var columns = await backups.ColumnsAsync(table, ct);
            foreach (var row in rows)
            {
                var bad = row.Select(p => p.Key).FirstOrDefault(c => !columns.Contains(c));
                if (bad is not null)
                    throw HttpException.BadRequest($"Table {table} has an unknown column \"{bad}\": the backup is from a different version");
            }
            tables[table] = rows;
        }
        if (!tables.TryGetValue("users", out var users) || users.Count == 0)
            throw HttpException.BadRequest("The backup has no user accounts, so nobody could sign in afterwards");

        var files = new Dictionary<string, string>();
        if (version >= 2)
        {
            var lmsNode = backup["files"]?["lms"];
            if (lmsNode is not null and not JsonObject) throw HttpException.BadRequest("The LMS file archive is damaged");
            foreach (var (key, encoded) in (lmsNode as JsonObject) ?? [])
            {
                var value = encoded is JsonValue ev && ev.GetValueKind() == JsonValueKind.String ? ev.GetValue<string>() : null;
                if (!LmsKey().IsMatch(key) || value is null || !Base64().IsMatch(value))
                    throw HttpException.BadRequest("The LMS file archive contains an invalid file");
                files[key] = value;
            }
        }
        foreach (var table in LmsFileTables)
            foreach (var row in tables.GetValueOrDefault(table) ?? [])
                if (row["attachment_key"] is JsonValue kv && kv.GetValueKind() == JsonValueKind.String
                    && kv.GetValue<string>() is { Length: > 0 } key && !files.ContainsKey(key))
                    throw HttpException.BadRequest($"The LMS file {key} is missing from the backup archive");

        foreach (var (key, encoded) in files) await lmsFiles.RestoreAsync(key, Convert.FromBase64String(encoded), ct);

        var restored = await backups.ReplaceAllAsync(tables, ct);
        return new JsonObject
        {
            ["tables"] = tables.Count,
            ["rows"] = restored,
            ["backupCreatedAt"] = backup["createdAt"]?.DeepClone(),
        };
    }
}
