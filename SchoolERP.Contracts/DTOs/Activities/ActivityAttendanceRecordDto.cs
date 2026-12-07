namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>One participant's attendance: attended|absent|registered.</summary>
public sealed record ActivityAttendanceRecordDto(int? StudentId, string? Status);
