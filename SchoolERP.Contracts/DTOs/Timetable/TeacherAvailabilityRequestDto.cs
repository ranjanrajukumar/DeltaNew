using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>{ staffId, blocked: [{ day, period }] }: replaces the periods a teacher cannot teach.</summary>
public sealed record TeacherAvailabilityRequestDto(int? StaffId, List<BlockedPeriodItemDto>? Blocked);

/// <summary>A day of the week (1-7) and a period (1-12).</summary>
public sealed record BlockedPeriodItemDto(int? Day, int? Period);
