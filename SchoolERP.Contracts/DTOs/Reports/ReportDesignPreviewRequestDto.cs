using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Reports;

/// <summary>POST /api/report-designer/designs/preview: { design, board? }.</summary>
public sealed record ReportDesignPreviewRequestDto(JsonObject? Design, JsonNode? Board);
