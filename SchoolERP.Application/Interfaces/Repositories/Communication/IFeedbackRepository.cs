using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Feedback and grievances (feedback) with their history (feedback_logs).</summary>
public interface IFeedbackRepository : IRepository<Feedback>
{
    Task<int?> MaxIdAsync(CancellationToken ct = default);
    Task<bool> TicketExistsAsync(string ticketNo, CancellationToken ct = default);

    /// <summary>The item with its student (and class) and history, tracked.</summary>
    Task<Feedback?> WithDetailAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Items with detail, newest first, at most 500: everything for an admin, otherwise what the user sent plus level-1 grievances
    /// (read-only).
    /// </summary>
    Task<List<Feedback>> ListAsync(bool admin, int userId, string? kind, string? status, CancellationToken ct = default);

    /// <summary>What one user sent (optionally about one child) with detail, newest first, at most 100 (read-only).</summary>
    Task<List<Feedback>> OwnAsync(int userId, int? studentId, CancellationToken ct = default);

    /// <summary>Open grievances below level 3 whose last action is before the cutoff, tracked.</summary>
    Task<List<Feedback>> StaleGrievancesAsync(DateTime cutoff, CancellationToken ct = default);

    void AddLog(FeedbackLog log);

    // who handles level 1
    Task<int?> ClassTeacherOfStudentAsync(int studentId, CancellationToken ct = default);
    Task<int?> StaffIdOfUserAsync(int userId, CancellationToken ct = default);

    /// <summary>The head of a staff member's department, or null.</summary>
    Task<int?> DepartmentHeadOfStaffAsync(int staffId, CancellationToken ct = default);

    /// <summary>The login of a staff member, or null.</summary>
    Task<int?> UserIdOfStaffAsync(int staffId, CancellationToken ct = default);
}
