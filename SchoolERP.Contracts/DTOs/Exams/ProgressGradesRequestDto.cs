using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/progress-card/groups/{groupId}/grades: a blank grade clears the cell.</summary>
public sealed record ProgressGradesRequestDto(List<ProgressGradeItemDto?>? Records);
