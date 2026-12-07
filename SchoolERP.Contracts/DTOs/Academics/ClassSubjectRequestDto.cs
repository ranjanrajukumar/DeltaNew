using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

public sealed record ClassSubjectRequestDto(int? ClassId, int? SubjectId, int? StaffId, string? Component, bool? IsElective, string? ElectiveGroup, int? PeriodsPerWeek, decimal? PracticalShare);
