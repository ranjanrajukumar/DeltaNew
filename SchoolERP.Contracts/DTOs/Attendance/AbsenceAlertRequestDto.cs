using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>{ studentId, date, method?, note? }: send an absence alert, or log that the guardian was told.</summary>
public sealed record AbsenceAlertRequestDto(int? StudentId, DateOnly? Date, string? Method, string? Note);
