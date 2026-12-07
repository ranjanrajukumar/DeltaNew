namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A published quiz for the student: the questions without answers, attempts used and the latest result.</summary>
public sealed record LmsStudentQuizDto(
    int Id, string Title, string? Description, DateOnly? DueOn, bool Overdue, int MaxAttempts, int AttemptCount, double? BestScore, double MaxScore,
    List<LmsQuizQuestionViewDto> Questions, LmsLatestAttemptDto? LatestAttempt);
