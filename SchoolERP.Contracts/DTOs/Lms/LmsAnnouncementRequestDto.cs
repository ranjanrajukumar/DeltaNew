namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A course announcement (published unless published is false).</summary>
public sealed record LmsAnnouncementRequestDto(string? Title, string? Body, bool? Published);
