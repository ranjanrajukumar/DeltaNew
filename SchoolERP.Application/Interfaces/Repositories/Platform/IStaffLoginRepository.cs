using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Staff logins managed under Users (the Node app's platform/users.routes.js; EF Core).</summary>
public interface IStaffLoginRepository : IRepository<User>
{
    /// <summary>Every login except parents and students, with its custom role, by id (read-only).</summary>
    Task<List<User>> StaffLoginsAsync(CancellationToken ct = default);

    /// <summary>"First Last" of every staff member, by id.</summary>
    Task<Dictionary<int, string>> StaffNamesAsync(CancellationToken ct = default);

    /// <summary>Active staff, by first then last name (read-only).</summary>
    Task<List<Staff>> ActiveStaffAsync(CancellationToken ct = default);

    /// <summary>Staff ids that already have a login.</summary>
    Task<HashSet<int>> LinkedStaffIdsAsync(CancellationToken ct = default);

    Task<bool> StaffExistsAsync(int staffId, CancellationToken ct = default);

    /// <summary>The login linked to this staff member (read-only); null when none.</summary>
    Task<User?> LinkedToStaffAsync(int staffId, CancellationToken ct = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);

    /// <summary>The custom role (read-only); null when none.</summary>
    Task<Role?> CustomRoleAsync(int roleId, CancellationToken ct = default);
}
