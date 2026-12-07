using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Course quizzes for staff (lms.quizzes.service.js): single and multiple choice, true/false and written questions with points,
/// the students' attempts and the teacher's review of written answers.
/// </summary>
public interface ILmsQuizService
{
    Task<List<LmsQuizListItemDto>> ListQuizzesAsync(int courseId, CancellationToken ct = default);

    /// <summary>Creates a quiz, or updates <paramref name="id"/> (its questions are frozen once it has attempts).</summary>
    Task<int> SaveQuizAsync(int courseId, LmsQuizRequestDto request, int? id = null, CancellationToken ct = default);
    Task DeleteQuizAsync(int courseId, int id, CancellationToken ct = default);
    Task<List<LmsQuizAttemptDto>> ListAttemptsAsync(int courseId, int quizId, CancellationToken ct = default);
    Task<LmsReviewResultDto> ReviewAttemptAsync(int courseId, int quizId, int attemptId, LmsReviewRequestDto request, CancellationToken ct = default);
}
