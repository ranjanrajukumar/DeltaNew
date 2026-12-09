using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>The master lists the forms choose from (the Node app's settings/masters.js), each list a row of master_types.</summary>
public interface IMastersService
{
    /// <summary>
    /// { types: [{ id, key, label, documents, system, sortOrder }], items: { key: [{ id, name, active, required, sortOrder }] } }.
    /// With <paramref name="type"/> (a list key) only that list's options are filled in.
    /// </summary>
    Task<JsonObject> ListAsync(string? type, CancellationToken ct = default);

    /// <summary>Adds an option: { type (the list key), name, required? }.</summary>
    Task<int> CreateAsync(MasterItemRequestDto request, CancellationToken ct = default);

    Task UpdateAsync(int id, MasterItemRequestDto request, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Adds a list of the school's own; returns its id and the key forms use for it.</summary>
    Task<(int Id, string Key)> CreateTypeAsync(MasterTypeRequestDto request, CancellationToken ct = default);

    /// <summary>Renames or moves a list. A built-in list keeps its key; only its label and position change.</summary>
    Task UpdateTypeAsync(int id, MasterTypeRequestDto request, CancellationToken ct = default);

    /// <summary>Deletes a list the school added, with its options. Built-in lists cannot be deleted.</summary>
    Task DeleteTypeAsync(int id, CancellationToken ct = default);
}
