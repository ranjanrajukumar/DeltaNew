using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Assignments (lms_assignments) and the students' submissions (lms_submissions).</summary>
public interface ILmsAssignmentRepository : IRepository<LmsAssignment>
{
    /// <summary>The course's assignments by due date then id (read-only).</summary>
    Task<List<LmsAssignment>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default);

    Task<LmsAssignment?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<LmsAssignment?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>The assignment with its course (read-only).</summary>
    Task<LmsAssignment?> GetWithCourseAsync(int id, CancellationToken ct = default);

    /// <summary>Submissions per assignment (only graded ones when <paramref name="gradedOnly"/>).</summary>
    Task<Dictionary<int, int>> SubmissionCountsAsync(IReadOnlyCollection<int> assignmentIds, bool gradedOnly, CancellationToken ct = default);

    Task<decimal?> TopScoreAsync(int assignmentId, CancellationToken ct = default);

    /// <summary>Submissions of these assignments by these students (or by everyone when <paramref name="studentIds"/> is null), without data (read-only).</summary>
    Task<List<LmsSubmission>> SubmissionsAsync(IReadOnlyCollection<int>? studentIds, IReadOnlyCollection<int> assignmentIds, CancellationToken ct = default);

    Task<LmsSubmission?> FindSubmissionAsync(int assignmentId, int studentId, CancellationToken ct = default);

    /// <summary>The submission with its file data (read-only).</summary>
    Task<LmsSubmission?> GetSubmissionAsync(int assignmentId, int studentId, CancellationToken ct = default);

    /// <summary>Submissions holding a stored file, of one assignment or of every assignment of a course, tracked.</summary>
    Task<List<LmsSubmission>> SubmissionsWithFilesAsync(int? assignmentId, int? courseId, CancellationToken ct = default);

    void AddSubmission(LmsSubmission submission);
}
