namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The assignment heading of the submissions list.</summary>
public sealed record LmsSubmissionsAssignmentDto(int Id, string Title, DateOnly? DueOn, int MaxScore);
