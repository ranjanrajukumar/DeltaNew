namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>One grade band of a grading rule: the grade and its lower limit in percent.</summary>
public sealed record GradeBandDto(string? Grade, decimal? Min);
