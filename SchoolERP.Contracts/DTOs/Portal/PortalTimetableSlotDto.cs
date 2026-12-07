namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A period of the child's class timetable.</summary>
public sealed record PortalTimetableSlotDto(int Id, int Day, int Period, string SubjectName, string? TeacherName);
