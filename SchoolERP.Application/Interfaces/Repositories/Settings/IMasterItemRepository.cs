using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>The master lists' options (religion, category, documents, ...): each built-in list's own table, and master_items for the lists a school added. Queries here span all of them.</summary>
public interface IMasterItemRepository : IRepository<MasterItem>
{
    /// <summary>Every option (of one list when <paramref name="typeId"/> is given), by position, then name.</summary>
    Task<List<MasterItem>> ListAsync(int? typeId, CancellationToken ct = default);

    /// <summary>How many options the list has ever had, deleted ones included (a list emptied on purpose is not refilled).</summary>
    Task<int> CountOfTypeAsync(int typeId, CancellationToken ct = default);

    /// <summary>Whether the list already has an option with this name.</summary>
    Task<bool> NameTakenAsync(int typeId, string name, CancellationToken ct = default);

    /// <summary>The highest position in the list; 0 when it is empty.</summary>
    Task<int> MaxSortOrderAsync(int typeId, CancellationToken ct = default);
}

/// <summary>The master lists themselves: table master_types.</summary>
public interface IMasterTypeRepository : IRepository<MasterType>
{
    /// <summary>Every list in display order.</summary>
    Task<List<MasterType>> ListAsync(CancellationToken ct = default);

    /// <summary>The list with this key, tracked; null when there is none.</summary>
    Task<MasterType?> FindByKeyAsync(string key, CancellationToken ct = default);

    /// <summary>Whether a list, deleted ones included, already uses this key (keys are never reused).</summary>
    Task<bool> KeyTakenAsync(string key, CancellationToken ct = default);

    Task<bool> LabelTakenAsync(string label, int? exceptId, CancellationToken ct = default);

    Task<int> MaxSortOrderAsync(CancellationToken ct = default);
}
