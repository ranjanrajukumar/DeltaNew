using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

/// <summary>POST /api/homework/{id}/submissions.</summary>
public sealed record HomeworkSubmissionsRequestDto(List<HomeworkSubmissionRecordDto>? Records);
