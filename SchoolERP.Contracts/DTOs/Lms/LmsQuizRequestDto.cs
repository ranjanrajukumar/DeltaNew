namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A quiz: 1 to 50 questions, attempts allowed (1 to 10), due date and visibility.</summary>
public sealed record LmsQuizRequestDto(
    string? Title, string? Description, List<LmsQuizQuestionRequestDto?>? Questions, double? MaxAttempts, string? DueOn, bool? Published);
