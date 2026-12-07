using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LmsAssignmentRepository(ApplicationDbContext db) : Repository<LmsAssignment>(db), ILmsAssignmentRepository
{
    private DbSet<LmsSubmission> Submissions => Db.Set<LmsSubmission>();

    /// <summary>Every column but the legacy base64 attachment data.</summary>
    private static readonly Expression<Func<LmsSubmission, LmsSubmission>> WithoutData = s => new LmsSubmission
    {
        Id = s.Id, AssignmentId = s.AssignmentId, StudentId = s.StudentId, Response = s.Response, ResourceUrl = s.ResourceUrl,
        AttachmentKey = s.AttachmentKey, AttachmentName = s.AttachmentName, AttachmentMime = s.AttachmentMime, AttachmentSize = s.AttachmentSize,
        SubmittedAt = s.SubmittedAt, Score = s.Score, Feedback = s.Feedback, GradedAt = s.GradedAt, GradedByName = s.GradedByName,
    };

    public Task<List<LmsAssignment>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default) =>
        Read.Where(a => a.CourseId == courseId && (!publishedOnly || a.Published)).OrderBy(a => a.DueOn).ThenBy(a => a.Id).ToListAsync(ct);

    public Task<LmsAssignment?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(a => a.Id == id && a.CourseId == courseId, ct);

    public Task<LmsAssignment?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default) =>
        Read.FirstOrDefaultAsync(a => a.Id == id && a.CourseId == courseId, ct);

    public Task<LmsAssignment?> GetWithCourseAsync(int id, CancellationToken ct = default) =>
        Read.Include(a => a.LmsCourse).FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Dictionary<int, int>> SubmissionCountsAsync(IReadOnlyCollection<int> assignmentIds, bool gradedOnly, CancellationToken ct = default) =>
        Submissions.Where(s => assignmentIds.Contains(s.AssignmentId) && (!gradedOnly || s.GradedAt != null)).GroupBy(s => s.AssignmentId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<decimal?> TopScoreAsync(int assignmentId, CancellationToken ct = default) =>
        Submissions.Where(s => s.AssignmentId == assignmentId).MaxAsync(s => s.Score, ct);

    public Task<List<LmsSubmission>> SubmissionsAsync(IReadOnlyCollection<int>? studentIds, IReadOnlyCollection<int> assignmentIds, CancellationToken ct = default) =>
        Submissions.AsNoTracking().Where(s => assignmentIds.Contains(s.AssignmentId) && (studentIds == null || studentIds.Contains(s.StudentId)))
            .OrderBy(s => s.Id).Select(WithoutData).ToListAsync(ct);

    public Task<LmsSubmission?> FindSubmissionAsync(int assignmentId, int studentId, CancellationToken ct = default) =>
        Submissions.FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);

    public Task<LmsSubmission?> GetSubmissionAsync(int assignmentId, int studentId, CancellationToken ct = default) =>
        Submissions.AsNoTracking().FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);

    public Task<List<LmsSubmission>> SubmissionsWithFilesAsync(int? assignmentId, int? courseId, CancellationToken ct = default) =>
        Submissions.Where(s => s.AttachmentKey != null && (assignmentId == null || s.AssignmentId == assignmentId)
            && (courseId == null || Set.Any(a => a.Id == s.AssignmentId && a.CourseId == courseId))).ToListAsync(ct);

    public void AddSubmission(LmsSubmission submission) => Submissions.Add(submission);
}
