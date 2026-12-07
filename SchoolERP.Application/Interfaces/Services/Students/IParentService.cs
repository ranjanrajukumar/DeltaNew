using SchoolERP.Contracts.DTOs.Portal;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>/api/parents (parents.routes.js): parent logins with their profile, and the children linked to each.</summary>
public interface IParentService
{
    Task<List<ParentResponseDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Creates the login and the profile together; returns the profile id.</summary>
    Task<int> CreateAsync(ParentRequestDto request, CancellationToken ct = default);

    /// <summary>Updates what was sent (a password replaces the login's).</summary>
    Task UpdateAsync(int id, ParentRequestDto request, CancellationToken ct = default);

    /// <summary>Removes the login; the profile and its child links go with it.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);

    Task LinkStudentAsync(int id, ParentLinkRequestDto request, CancellationToken ct = default);

    Task UnlinkStudentAsync(int id, int studentId, CancellationToken ct = default);
}
