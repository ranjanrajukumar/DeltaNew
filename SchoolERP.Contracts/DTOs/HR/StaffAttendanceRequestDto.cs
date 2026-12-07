using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ date, records: [{ staffId, status }] }: a day's staff marks.</summary>
public sealed record StaffAttendanceRequestDto(string? Date, List<StaffAttendanceMarkDto?>? Records);
