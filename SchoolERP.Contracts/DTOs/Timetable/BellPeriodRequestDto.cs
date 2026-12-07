using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>One row of PUT /api/timetable/periods (the body is an array of these): { period, label, kind: class|break, start, end }.</summary>
public sealed record BellPeriodRequestDto(int? Period, string? Label, string? Kind, string? Start, string? End);
