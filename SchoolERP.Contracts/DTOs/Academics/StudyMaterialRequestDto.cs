using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

public sealed record StudyMaterialRequestDto(int? ClassId, int? SubjectId, string? Title, string? Url, string? Description);
