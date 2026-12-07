namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>An assignment column of the gradebook.</summary>
public sealed record LmsGradebookAssignmentDto(int Id, string Title, int MaxScore);
