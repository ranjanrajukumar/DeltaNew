using SchoolERP.Contracts.DTOs.Fees;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Fee groups: reusable bundles of fee items applied to a class in one step (the Node app's finance/feeGroups.service.js).</summary>
public interface IFeeGroupsService
{
    Task<List<object>> ListAsync(CancellationToken ct = default);

    /// <summary>Creates (id null) or renames a group { name, description }; returns its id.</summary>
    Task<int> SaveAsync(int? id, FeeGroupRequestDto request, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Adds an item { title, amount, dueDate? }; returns its id.</summary>
    Task<int> AddItemAsync(int groupId, FeeGroupItemRequestDto request, CancellationToken ct = default);

    Task DeleteItemAsync(int groupId, int itemId, CancellationToken ct = default);

    /// <summary>Adds the items to a class's fee structure and, with bill, bills the class's active students.</summary>
    Task<object> ApplyAsync(int groupId, FeeGroupApplyRequestDto request, CancellationToken ct = default);
}
