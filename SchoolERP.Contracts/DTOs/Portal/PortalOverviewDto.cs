namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>The child at a glance: class teacher, 30-day attendance and fee position.</summary>
public sealed record PortalOverviewDto(ClassTeacherDto? ClassTeacher, PortalAttendanceSummaryDto Attendance, PortalFeeSummaryDto Fees);
