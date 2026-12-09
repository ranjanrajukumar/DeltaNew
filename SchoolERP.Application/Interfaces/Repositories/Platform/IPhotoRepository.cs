using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Photos of students, staff, enquiries and the school logo (the Node app's photos/photos.routes.js; EF Core, hard-deleted).</summary>
public interface IPhotoRepository : IRepository<Photo>
{
    /// <summary>The photo (read-only); null when none.</summary>
    Task<Photo?> GetAsync(string entity, int entityId, CancellationToken ct = default);

    /// <summary>Which of these records have a photo.</summary>
    Task<List<int>> EntityIdsWithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>The record's photo rows, tracked.</summary>
    Task<List<Photo>> ListTrackedAsync(string entity, int entityId, CancellationToken ct = default);

    /// <summary>Whether the owning record exists: <paramref name="ownerTable"/> is student, staff or admission.</summary>
    Task<bool> OwnerExistsAsync(string ownerTable, int id, CancellationToken ct = default);
}
