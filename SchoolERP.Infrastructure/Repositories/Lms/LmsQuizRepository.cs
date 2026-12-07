using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsQuizRepository(ApplicationDbContext db) : Repository<LmsQuiz>(db), ILmsQuizRepository
{
    private DbSet<LmsQuizAttempt> Attempts => Db.Set<LmsQuizAttempt>();

    public Task<List<LmsQuiz>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default) =>
        Read.Where(q => q.CourseId == courseId && (!publishedOnly || q.Published)).OrderBy(q => q.Id).ToListAsync(ct);

    public Task<LmsQuiz?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, ct);

    public Task<LmsQuiz?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, ct);

    public Task<LmsQuiz?> LearnerQuizAsync(int id, int? classId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(q => q.Id == id && q.Published && q.LmsCourse != null && q.LmsCourse.ClassId == classId && q.LmsCourse.Published, ct);

    public Task<Dictionary<int, int>> AttemptCountsAsync(IReadOnlyCollection<int> quizIds, CancellationToken ct = default) =>
        Attempts.Where(a => quizIds.Contains(a.QuizId)).GroupBy(a => a.QuizId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<List<LmsQuizAttempt>> AttemptsWithStudentAsync(int quizId, CancellationToken ct = default) =>
        Attempts.AsNoTracking().Include(a => a.Student)
            .Where(a => a.QuizId == quizId && a.Student != null).OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id).ToListAsync(ct);

    public Task<LmsQuizAttempt?> FindAttemptAsync(int id, int quizId, CancellationToken ct = default) =>
        Attempts.FirstOrDefaultAsync(a => a.Id == id && a.QuizId == quizId, ct);

    public Task<List<LmsQuizAttempt>> AttemptsAsync(IReadOnlyCollection<int> studentIds, IReadOnlyCollection<int> quizIds, CancellationToken ct = default) =>
        Attempts.AsNoTracking().Where(a => studentIds.Contains(a.StudentId) && quizIds.Contains(a.QuizId))
            .OrderByDescending(a => a.AttemptNo).ThenByDescending(a => a.Id).ToListAsync(ct);

    public void AddAttempt(LmsQuizAttempt attempt) => Attempts.Add(attempt);
}
