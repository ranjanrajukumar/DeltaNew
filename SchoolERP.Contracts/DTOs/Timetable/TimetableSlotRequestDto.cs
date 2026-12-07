using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>{ classId, day, period, subjectId, staffId?, roomId? }: place a subject in a class period.</summary>
public sealed record TimetableSlotRequestDto(int? ClassId, int? Day, int? Period, int? SubjectId, int? StaffId, int? RoomId);
