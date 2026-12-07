using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Students;

/// <summary>{ classSubjectIds: [] }: the electives a student takes.</summary>
public sealed record StudentElectivesRequestDto(List<int>? ClassSubjectIds);
