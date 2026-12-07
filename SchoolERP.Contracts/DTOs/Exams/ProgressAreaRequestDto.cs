using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/progress-card/areas: a co-scholastic area (category defaults to Skills).</summary>
public sealed record ProgressAreaRequestDto(string? Name, string? Category);
