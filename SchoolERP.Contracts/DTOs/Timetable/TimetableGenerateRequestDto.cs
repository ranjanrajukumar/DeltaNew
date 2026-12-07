using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>{ classIds?: [], replace?: boolean, days?: [1..7], maxTeacherPerDay?: n }: fill the week automatically.</summary>
public sealed record TimetableGenerateRequestDto(List<int>? ClassIds, bool? Replace, List<int>? Days, int? MaxTeacherPerDay);
