using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Settings;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Campuses (the Node app's settings/branches.routes.js).</summary>
public interface IBranchesService
{
    /// <summary>Every campus (main first) with its classCount.</summary>
    Task<List<JsonObject>> ListAsync(CancellationToken ct = default);

    Task<int> CreateAsync(BranchRequestDto request, CancellationToken ct = default);

    Task UpdateAsync(int id, BranchRequestDto request, CancellationToken ct = default);

    /// <summary>Makes this the main campus and clears the flag on the others, together.</summary>
    Task MakeMainAsync(int id, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
