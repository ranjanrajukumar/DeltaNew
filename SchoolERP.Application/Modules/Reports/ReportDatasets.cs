using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Modules.Reports.Designer;

namespace SchoolERP.Application.Modules.Reports;

/// <summary>
/// The datasets a custom report can read, and the run-on-demand report over them (settings/data.service.js: EXPORTS, datasetColumns,
/// checkReportRequest, runReport, reportCsv). The rows come from <see cref="IReportQueryRepository.DatasetRowsAsync"/>.
/// </summary>
public static class ReportDatasets
{
    public sealed record Dataset(string Key, string Label, string[] Columns);

    public static readonly Dataset[] All =
    [
        new("students", "Students",
        [
            "admissionNo", "rollNo", "firstName", "middleName", "lastName", "dob", "gender", "admissionDate", "class", "fatherName",
            "fatherPhone", "motherName", "motherPhone", "guardianName", "guardianPhone", "guardianEmail", "email", "phone", "address",
            "city", "state", "pincode", "nationality", "religion", "category", "previousSchool", "status",
        ]),
        new("staff", "Staff",
        [
            "staffNo", "firstName", "middleName", "lastName", "gender", "designation", "phone", "email", "joinDate", "qualification",
            "experienceYears", "employmentType", "status",
        ]),
        new("fees", "Fees", ["admissionNo", "student", "title", "amount", "paidAmount", "balance", "dueDate"]),
        new("payments", "Payments", ["receiptNo", "paidOn", "admissionNo", "student", "title", "amount", "method"]),
        new("books", "Library books", ["title", "author", "isbn", "copies", "available"]),
        new("inventory", "Inventory items", ["name", "unit", "quantity", "reorderLevel"]),
        new("admissions", "Admission applicants", ["applicantName", "dob", "gender", "guardianName", "guardianPhone", "class", "status", "source"]),
    ];

    public const int ReportLimit = 5000;

    private static readonly string[] Ops = ["contains", "equals", "not_equals", "greater", "less", "empty", "not_empty", "on_or_after", "on_or_before", "one_of"];

    public static Dataset? Find(string? key) => All.FirstOrDefault(d => d.Key == key);

    /// <summary>GET /api/data/datasets and /api/report-designer/designs/fields: [{ key, label, columns }]</summary>
    public static List<object> Columns() => All.Select(d => (object)new { key = d.Key, label = d.Label, columns = d.Columns }).ToList();

    /// <summary>A filter as sent: { column, op, value } where value is text, or a list of text for one_of.</summary>
    public sealed record Filter(string? Column, string? Op, JsonNode? Value);

    /// <summary>A report request: { dataset, columns, filters, sortBy, sortDir }.</summary>
    public sealed record Request(string? Dataset, List<string>? Columns, List<Filter> Filters, string? SortBy, string? SortDir);

    public sealed record Result(List<string> Columns, int Total, bool Truncated, List<Dictionary<string, object?>> Rows);

    /// <summary>A request from its JSON ({ dataset, columns, filters, sortBy, sortDir }).</summary>
    public static Request FromJson(JsonObject? json)
    {
        json ??= [];
        List<string>? columns = json["columns"] is JsonArray cols ? cols.Select(c => JsValues.Text(JsValues.FromNode(c))).ToList() : null;
        if (json["filters"] is not null and not JsonArray) throw HttpException.BadRequest("Use at most 10 filters");
        var filters = (json["filters"] as JsonArray ?? []).Select(f => new Filter(
            f?["column"] is { } c ? JsValues.Text(JsValues.FromNode(c)) : null,
            f?["op"] is { } o ? JsValues.Text(JsValues.FromNode(o)) : null,
            f?["value"]?.DeepClone())).ToList();
        return new Request(JsValues.Str(json["dataset"]), columns, filters,
            JsValues.TruthyNode(json["sortBy"]) ? JsValues.Text(JsValues.FromNode(json["sortBy"])) : null, JsValues.Str(json["sortDir"]));
    }

    /// <summary>The request back as JSON, for storing it in a template.</summary>
    public static JsonArray FiltersJson(IEnumerable<Filter> filters) =>
        new(filters.Select(f => (JsonNode)new JsonObject { ["column"] = f.Column, ["op"] = f.Op, ["value"] = f.Value?.DeepClone() }).ToArray());

    /// <summary>Refuses a request that names an unknown dataset, column, filter or sort. Returns the dataset and the columns to show.</summary>
    public static (Dataset Source, List<string> Shown) Check(Request request)
    {
        var source = Find(request.Dataset) ?? throw HttpException.BadRequest("Choose a dataset");
        var allowed = source.Columns.ToHashSet();
        var shown = request.Columns is { Count: > 0 } ? request.Columns : source.Columns.ToList();
        if (shown.Any(c => !allowed.Contains(c))) throw HttpException.BadRequest("Unknown column");
        if (request.Filters.Count > 12) throw HttpException.BadRequest("Use at most 10 filters");
        foreach (var f in request.Filters)
        {
            if (f.Column is null || !allowed.Contains(f.Column)) throw HttpException.BadRequest("Unknown filter column");
            if (f.Op is null || !Ops.Contains(f.Op)) throw HttpException.BadRequest("Unknown filter type");
            if (f.Op == "one_of" && !(f.Value is JsonArray list && list.Count <= 500 && list.All(v => JsValues.Str(v) is not null)))
                throw HttpException.BadRequest("“one of” needs a list of up to 500 values");
        }
        if (!string.IsNullOrEmpty(request.SortBy) && !allowed.Contains(request.SortBy)) throw HttpException.BadRequest("Unknown sort column");
        return (source, shown);
    }

    private static bool Matches(object? value, Filter f)
    {
        var text = value is null ? "" : JsValues.Text(value);
        if (f.Op == "one_of") return f.Value is JsonArray list && list.Any(v => JsValues.Str(v) == text);
        var w = f.Value is null ? "" : JsValues.Text(JsValues.FromNode(f.Value));
        switch (f.Op)
        {
            case "contains":
                return text.Contains(w, StringComparison.OrdinalIgnoreCase);
            case "equals":
                return string.Equals(text, w, StringComparison.OrdinalIgnoreCase);
            case "not_equals":
                return !string.Equals(text, w, StringComparison.OrdinalIgnoreCase);
            case "greater":
                return JsValues.IsNumeric(text) && JsValues.IsNumeric(w)
                    ? JsValues.ToNumber(text) > JsValues.ToNumber(w)
                    : string.CompareOrdinal(text, w) > 0;
            case "less":
                return JsValues.IsNumeric(text) && JsValues.IsNumeric(w)
                    ? JsValues.ToNumber(text) < JsValues.ToNumber(w)
                    : text != "" && string.CompareOrdinal(text, w) < 0;
            case "on_or_after":
                return text != "" && string.CompareOrdinal(text.Length > 10 ? text[..10] : text, w) >= 0;
            case "on_or_before":
                return text != "" && string.CompareOrdinal(text.Length > 10 ? text[..10] : text, w) <= 0;
            case "empty":
                return text == "";
            case "not_empty":
                return text != "";
            default:
                return false;
        }
    }

    /// <summary>Runs a report: the dataset's rows, filtered, sorted, cut to the columns shown (at most 5000 rows).</summary>
    public static async Task<Result> RunAsync(IReportQueryRepository queries, Request request, CancellationToken ct)
    {
        var (source, shown) = Check(request);
        var rows = (await queries.DatasetRowsAsync(source.Key, ct))
            .Where(row => request.Filters.All(f => Matches(row.GetValueOrDefault(f.Column!), f))).ToList();
        if (!string.IsNullOrEmpty(request.SortBy))
        {
            var dir = request.SortDir == "desc" ? -1 : 1;
            var key = request.SortBy;
            rows = rows.OrderBy(r => r, Comparer<Dictionary<string, object?>>.Create((a, b) =>
                JsValues.CompareValues(a.GetValueOrDefault(key), b.GetValueOrDefault(key)) * dir)).ToList();
        }
        var total = rows.Count;
        return new Result(shown, total, total > ReportLimit,
            rows.Take(ReportLimit).Select(r => shown.ToDictionary(c => c, c => r.GetValueOrDefault(c) ?? "")).ToList());
    }

    /// <summary>{ columns, total, truncated, rows } as the JSON the screens read.</summary>
    public static JsonObject ResultJson(Result result) => new()
    {
        ["columns"] = new JsonArray(result.Columns.Select(c => (JsonNode?)JsonValue.Create(c)).ToArray()),
        ["total"] = result.Total,
        ["truncated"] = result.Truncated,
        ["rows"] = new JsonArray(result.Rows.Select(r => (JsonNode?)RowJson(r)).ToArray()),
    };

    public static JsonObject RowJson(IReadOnlyDictionary<string, object?> row)
    {
        var o = new JsonObject();
        foreach (var (k, v) in row) o[k] = JsValues.ToNode(v);
        return o;
    }

    private static readonly System.Text.RegularExpressions.Regex FormulaStart = new("^[=+\\-@\\t\\r]");

    private static string Cell(object? value)
    {
        if (value is null) return "";
        var text = JsValues.Text(value);
        if (value is string && FormulaStart.IsMatch(text)) text = "'" + text;
        return text.IndexOfAny(['"', ',', '\r', '\n']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    /// <summary>utils/csv.js toCsv with the columns as their own headings (starts with a BOM so Excel reads UTF-8).</summary>
    public static string Csv(Result result)
    {
        var lines = new List<string> { string.Join(",", result.Columns.Select(c => Cell(c))) };
        foreach (var row in result.Rows) lines.Add(string.Join(",", result.Columns.Select(c => Cell(row.GetValueOrDefault(c)))));
        return "﻿" + string.Join("\r\n", lines) + "\r\n";
    }
}
