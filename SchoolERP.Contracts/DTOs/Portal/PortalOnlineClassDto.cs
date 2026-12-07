namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A live class of the child's class, with its joining link.</summary>
public sealed record PortalOnlineClassDto(
    int Id, string Title, string? SubjectName, DateOnly ClassDate, string StartTime, string? EndTime, string Link, string? TeacherName, string? Notes, bool Today);
