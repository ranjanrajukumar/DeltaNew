namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>{ records: [{ studentId, status }] }</summary>
public sealed record ActivityAttendanceRequestDto(List<ActivityAttendanceRecordDto?>? Records);
