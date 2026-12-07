namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>Night roll call for a date: records [{ studentId, status: present|absent|leave }].</summary>
public sealed record HostelAttendanceRequestDto(DateOnly? Date, List<HostelAttendanceItemDto?>? Records);

/// <summary>One boarder's mark.</summary>
public sealed record HostelAttendanceItemDto(int? StudentId, string? Status);
