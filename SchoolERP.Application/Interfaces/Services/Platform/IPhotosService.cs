using SchoolERP.Application.Modules.Files;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>/api/photos: one picture per record (student, staff, enquiry, their signatures, the school logo), stored as bytes.</summary>
public interface IPhotosService
{
    /// <summary>Which of these records have a photo; empty for roles that may not see pictures.</summary>
    Task<List<int>> WhichHavePhotoAsync(string entity, string? ids, CancellationToken ct = default);

    /// <summary>The picture; null when the record has none yet (a normal case, not an error).</summary>
    Task<FilesService.Download?> ReadAsync(string entity, string id, CancellationToken ct = default);

    /// <summary>Replaces the record's photo with these bytes (JPEG, PNG or WebP, judged from the bytes).</summary>
    Task<(int Size, string MimeType)> SaveAsync(string entity, string id, string? originalName, byte[] bytes, CancellationToken ct = default);

    Task DeleteAsync(string entity, string id, CancellationToken ct = default);
}
