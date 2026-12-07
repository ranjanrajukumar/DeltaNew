namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A quiz column of the gradebook.</summary>
public sealed record LmsGradebookQuizDto(int Id, string Title, double MaxScore);
