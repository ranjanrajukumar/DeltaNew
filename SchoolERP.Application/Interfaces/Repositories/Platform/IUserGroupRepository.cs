using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>User groups and their members (the Node app's platform/userGroups.routes.js; EF Core).</summary>
public interface IUserGroupRepository : IRepository<UserGroup>
{
    /// <summary>Every group by name with its members and their logins (read-only).</summary>
    Task<List<UserGroup>> ListWithMembersAsync(CancellationToken ct = default);

    /// <summary>Logins with one of these roles, by name (read-only).</summary>
    Task<List<User>> UsersWithRolesAsync(IReadOnlyCollection<string> roles, CancellationToken ct = default);

    /// <summary>The login (read-only); null when none.</summary>
    Task<User?> UserAsync(int userId, CancellationToken ct = default);

    Task<bool> IsMemberAsync(int groupId, int userId, CancellationToken ct = default);

    /// <summary>The group's member rows, tracked (only those of one login when <paramref name="userId"/> is given).</summary>
    Task<List<UserGroupMember>> MembersAsync(int groupId, int? userId, CancellationToken ct = default);

    void AddMember(UserGroupMember member);

    void RemoveMembers(IEnumerable<UserGroupMember> members);
}
