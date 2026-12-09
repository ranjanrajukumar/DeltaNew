using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Reports;

/// <summary>
/// A saved report (POST and PUT /api/report-designer/templates). <c>config</c> is a table report
/// ({ dataset, columns, filters, sortBy, sortDir, dateColumn, dateFrom, dateTo, title }) or a visual design ({ kind: 'design', design }).
/// <c>roles</c> is a list or comma-separated text; <c>pages</c> a list of page keys.
/// </summary>
public sealed record ReportTemplateRequestDto(
    string? Name, string? Description, JsonNode? FolderId, JsonNode? Pages, JsonNode? Roles, JsonNode? Board, JsonObject? Config);
