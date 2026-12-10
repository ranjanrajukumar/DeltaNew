using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>A file of tblStudentImage without its bytes: what lists show.</summary>
public sealed record StudentImageInfo(int IdCode, int StudentId, string FormName, string Category, int? MasterId, int Size, string MimeType,
    DateTime UploadedOn, string? UploadedBy);

/// <summary>tblStudentImage: the pictures and documents of students and applicants (EF Core, hard-deleted).</summary>
public interface IStudentImageRepository
{
    /// <summary>
    /// The picture of this category to show (with its bytes): the record's own, else that of the record linked to it
    /// (an enquiry/application and its registration share their pictures). Null when neither has one.
    /// </summary>
    Task<StudentImage?> PictureAsync(string form, int ownerId, string category, CancellationToken ct = default);

    /// <summary>Only the record's own picture of this category; null when none.</summary>
    Task<StudentImage?> OwnPictureAsync(string form, int ownerId, string category, CancellationToken ct = default);

    /// <summary>The pictures of this category on the record and on its linked record, tracked.</summary>
    Task<List<StudentImage>> LinkedPicturesTrackedAsync(string form, int ownerId, string category, CancellationToken ct = default);

    /// <summary>Which of these records have a picture of this category, their own or their linked record's.</summary>
    Task<HashSet<int>> OwnersWithPictureAsync(string form, string category, IReadOnlyCollection<int> ownerIds, CancellationToken ct = default);

    /// <summary>The record's files of these categories, tracked (all its files when <paramref name="categories"/> is null).</summary>
    Task<List<StudentImage>> ListTrackedAsync(string form, int ownerId, IReadOnlyCollection<string>? categories, CancellationToken ct = default);

    /// <summary>The record's documents (every file that is not a picture), without their bytes, oldest first.</summary>
    Task<List<StudentImageInfo>> DocumentsAsync(string form, int ownerId, CancellationToken ct = default);

    /// <summary>The record's files, without their bytes, newest first; only <paramref name="pictures"/> or only documents when set.</summary>
    Task<List<StudentImageInfo>> ListAsync(string form, int ownerId, bool? pictures, CancellationToken ct = default);

    /// <summary>The record's documents with their bytes, oldest first, for copying them on.</summary>
    Task<List<StudentImage>> DocumentsWithDataAsync(string form, int ownerId, CancellationToken ct = default);

    Task<int> CountDocumentsAsync(string form, int ownerId, CancellationToken ct = default);

    /// <summary>One file (tracked), only when it belongs to this record.</summary>
    Task<StudentImage?> FindAsync(string form, int ownerId, int idCode, CancellationToken ct = default);

    /// <summary>One file (tracked), whoever it belongs to.</summary>
    Task<StudentImage?> FindAsync(int idCode, CancellationToken ct = default);

    /// <summary>The Master data entry of this list (application_document / student_document) with this name; null when none.</summary>
    Task<int?> MasterIdAsync(string listKey, string name, CancellationToken ct = default);

    /// <summary>Removes every file of the record now (not part of the unit of work).</summary>
    Task DeleteAllAsync(string form, int ownerId, CancellationToken ct = default);

    void Add(StudentImage image);

    void Remove(StudentImage image);

    void RemoveRange(IEnumerable<StudentImage> images);
}
