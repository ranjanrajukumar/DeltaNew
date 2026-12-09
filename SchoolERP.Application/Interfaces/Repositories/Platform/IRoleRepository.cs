using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Custom roles (the Node app's platform/roles.routes.js; EF Core).</summary>
public interface IRoleRepository : IRepository<Role>
{
    /// <summary>How many logins hold each custom role, by role id.</summary>
    Task<Dictionary<int, int>> UserCountsAsync(CancellationToken ct = default);

    Task<int> UserCountAsync(int roleId, CancellationToken ct = default);

    /// <summary>The logins holding this custom role, tracked.</summary>
    Task<List<User>> UsersWithRoleAsync(int roleId, CancellationToken ct = default);
}
