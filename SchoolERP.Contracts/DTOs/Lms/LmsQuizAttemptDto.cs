namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A student's attempt at a quiz, for the teacher's review.</summary>
public sealed record LmsQuizAttemptDto(
    int Id, int StudentId, string StudentName, string AdmissionNo, DateTime CompletedAt, double Score, double MaxScore, string ReviewStatus,
    string? Feedback, List<LmsQuizAttemptQuestionDto> Questions);
