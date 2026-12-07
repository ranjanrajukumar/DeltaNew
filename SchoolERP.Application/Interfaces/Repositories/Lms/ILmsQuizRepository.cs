using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Quizzes (lms_quizzes) and the students' attempts (lms_quiz_attempts).</summary>
public interface ILmsQuizRepository : IRepository<LmsQuiz>
{
    /// <summary>The course's quizzes by id (read-only).</summary>
    Task<List<LmsQuiz>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default);

    Task<LmsQuiz?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<LmsQuiz?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>A published quiz of a published course of this class (read-only).</summary>
    Task<LmsQuiz?> LearnerQuizAsync(int id, int? classId, CancellationToken ct = default);

    Task<Dictionary<int, int>> AttemptCountsAsync(IReadOnlyCollection<int> quizIds, CancellationToken ct = default);

    /// <summary>The quiz's attempts with the student, latest first (read-only).</summary>
    Task<List<LmsQuizAttempt>> AttemptsWithStudentAsync(int quizId, CancellationToken ct = default);

    Task<LmsQuizAttempt?> FindAttemptAsync(int id, int quizId, CancellationToken ct = default);

    /// <summary>Attempts of these students at these quizzes, highest attempt number first (read-only).</summary>
    Task<List<LmsQuizAttempt>> AttemptsAsync(IReadOnlyCollection<int> studentIds, IReadOnlyCollection<int> quizIds, CancellationToken ct = default);

    void AddAttempt(LmsQuizAttempt attempt);
}
