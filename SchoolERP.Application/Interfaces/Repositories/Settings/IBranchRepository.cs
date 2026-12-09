using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Campuses (table branches).</summary>
public interface IBranchRepository : IRepository<Branch>
{
    /// <summary>Every campus, the main one first, then by name; read-only.</summary>
    Task<List<Branch>> ListMainFirstAsync(CancellationToken ct = default);

    /// <summary>How many classes each campus has (campuses without classes are left out).</summary>
    Task<Dictionary<int, int>> ClassCountsAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Every campus, tracked (to move the main flag).</summary>
    Task<List<Branch>> AllTrackedAsync(CancellationToken ct = default);

    Task<bool> HasClassesAsync(int branchId, CancellationToken ct = default);
}
