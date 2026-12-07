namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One quiz of a gradebook row.</summary>
public sealed record LmsGradebookQuizCellDto(int Attempts, double? BestScore, double MaxScore);
