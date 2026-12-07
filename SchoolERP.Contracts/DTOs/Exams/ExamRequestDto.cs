using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams and PUT /api/exams/{id}: the whitelisted exam fields (a blank clears a field on update).</summary>
public sealed record ExamRequestDto(string? Name, int? ClassId, DateOnly? StartDate, DateOnly? EndDate, int? MaxMarks);
