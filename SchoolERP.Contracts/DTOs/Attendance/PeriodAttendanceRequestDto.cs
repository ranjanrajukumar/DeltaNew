using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>{ classId, date, period, subjectId?, records: [{ studentId, status }] }: one period's marks for a class.</summary>
public sealed record PeriodAttendanceRequestDto(
    int? ClassId, DateOnly? Date, int? Period, int? SubjectId, List<PeriodAttendanceRecordItemDto>? Records);

/// <summary>One student's mark for the period.</summary>
public sealed record PeriodAttendanceRecordItemDto(int? StudentId, string? Status);
