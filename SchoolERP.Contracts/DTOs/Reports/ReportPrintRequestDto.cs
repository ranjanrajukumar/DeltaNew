using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Reports;

/// <summary>POST /api/report-designer/print: { templateId } for a saved table report, or { request, title } for an unsaved one.</summary>
public sealed record ReportPrintRequestDto(JsonNode? TemplateId, JsonObject? Request, string? Title);
