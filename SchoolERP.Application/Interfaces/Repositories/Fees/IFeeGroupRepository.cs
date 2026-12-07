using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Fee groups (reusable bundles of fee items) and their items (EF Core).</summary>
public interface IFeeGroupRepository : IRepository<FeeGroup>
{
    /// <summary>Every group by name with its items by id (read-only).</summary>
    Task<List<FeeGroup>> ListWithItemsAsync(CancellationToken ct = default);

    /// <summary>One group with its items by id (read-only); null when there is none.</summary>
    Task<FeeGroup?> WithItemsAsync(int id, CancellationToken ct = default);

    Task<bool> ItemTitleExistsAsync(int groupId, string title, CancellationToken ct = default);

    /// <summary>The item of this group, tracked; null when there is none.</summary>
    Task<FeeGroupItem?> FindItemAsync(int groupId, int itemId, CancellationToken ct = default);

    void AddItem(FeeGroupItem item);

    void RemoveItem(FeeGroupItem item);
}
