using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Settings;

/// <summary>
/// POST /api/data/report (and /report/csv): a dataset, the columns to show (all when empty), filters and a sort.
/// </summary>
public sealed record DataReportRequestDto(
    string? Dataset, List<string>? Columns, List<DataReportFilterDto>? Filters, string? SortBy, string? SortDir);

/// <summary>
/// One report filter: { column, op, value }. op is contains | equals | not_equals | greater | less | empty | not_empty |
/// on_or_after | on_or_before | one_of; value is text, or a list of text for one_of.
/// </summary>
public sealed record DataReportFilterDto(string? Column, string? Op, JsonNode? Value);
