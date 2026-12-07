using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Student logins (student_accounts): one per student, linking a users row to the student.</summary>
public interface IStudentAccountRepository : IRepository<StudentAccount>
{
    /// <summary>Every account with its login and student (and the student's class), newest first (read-only).</summary>
    Task<List<StudentAccount>> ListWithStudentAsync(CancellationToken ct = default);

    /// <summary>The account of a login user with its student (read-only); null when the user is not a student.</summary>
    Task<StudentAccount?> ForUserWithStudentAsync(int userId, CancellationToken ct = default);

    Task<bool> StudentHasLoginAsync(int studentId, CancellationToken ct = default);
}
