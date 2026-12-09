using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Reports;

/// <summary>POST /api/report-designer/runs: { templateId, format: 'pdf' | 'xlsx' }.</summary>
public sealed record ReportRunRequestDto(JsonNode? TemplateId, string? Format);
