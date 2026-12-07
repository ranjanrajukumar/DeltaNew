namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The course gradebook: column headings and one row per enrolled active student.</summary>
public sealed record LmsGradebookDto(List<LmsGradebookAssignmentDto> Assignments, List<LmsGradebookQuizDto> Quizzes, List<LmsGradebookRowDto> Rows);
