using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Sign-in history and parent activity (the Node app's platform/loginActivity.js; EF Core).</summary>
public interface ILoginActivityRepository
{
    /// <summary>Newest first, at most <paramref name="limit"/>.</summary>
    Task<List<LoginEvent>> RecentAsync(string? role, bool? success, int limit, CancellationToken ct = default);

    /// <summary>Parents that have a login, by name, with their login and children (read-only).</summary>
    Task<List<Parent>> ParentsWithLoginAsync(CancellationToken ct = default);

    /// <summary>Successful sign-ins of these logins: the latest and how many, by user id.</summary>
    Task<Dictionary<int, (DateTime LastLogin, int Logins)>> LoginStatsAsync(IReadOnlyCollection<int> userIds, CancellationToken ct = default);

    /// <summary>Name of every parent login, by user id.</summary>
    Task<Dictionary<int, string>> ParentUserNamesAsync(CancellationToken ct = default);

    /// <summary>Leave requests made by these logins, newest first, with the student (read-only).</summary>
    Task<List<StudentLeave>> LeavesRequestedByAsync(IReadOnlyCollection<int> userIds, int limit, CancellationToken ct = default);

    /// <summary>Certificate requests made by these logins, newest first, with the student (read-only).</summary>
    Task<List<DocumentRequest>> DocumentsRequestedByAsync(IReadOnlyCollection<int> userIds, int limit, CancellationToken ct = default);

    /// <summary>Revaluation requests made by these logins, newest first, with the student (read-only).</summary>
    Task<List<RevaluationRequest>> RevaluationsRequestedByAsync(IReadOnlyCollection<int> userIds, int limit, CancellationToken ct = default);
}
