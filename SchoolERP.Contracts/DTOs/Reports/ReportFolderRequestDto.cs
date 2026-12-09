namespace SchoolERP.Contracts.DTOs.Reports;

/// <summary>A report folder (POST and PUT /api/report-designer/folders).</summary>
public sealed record ReportFolderRequestDto(string? Name, string? Description);
