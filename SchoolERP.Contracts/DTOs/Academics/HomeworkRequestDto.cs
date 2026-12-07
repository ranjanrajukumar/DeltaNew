using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

public sealed record HomeworkRequestDto(int? ClassId, int? SubjectId, string? Title, string? Description, DateOnly? AssignedOn, DateOnly? DueDate, int? MaxMarks);
