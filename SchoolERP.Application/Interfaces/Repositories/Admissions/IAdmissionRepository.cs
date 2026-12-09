using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Admissions (enquiries, applications, offers), their documents and photos (EF Core).</summary>
public interface IAdmissionRepository : IRepository<Admission>
{
    /// <summary>One free-text word: a LIKE pattern (already escaped, with %…%) and the record number it may stand for.</summary>
    public sealed record SearchTerm(string Like, int? Number);

    /// <summary>Applications page filter. Tab: review | assessment | offer | enrolled | draft | null (every application).</summary>
    public sealed record ApplicationFilter(string? Tab, int? ClassId, string? AcademicYear, IReadOnlyList<SearchTerm> Terms);

    /// <summary>Enquiries page filter. Tab: new | followup | converted | deleted | null (everything but drafts).</summary>
    public sealed record EnquiryFilter(
        string? Tab, DateOnly Today, int? ClassId, string? Stage, string? Source, DateOnly? From, DateOnly? To, bool Visit,
        IReadOnlyList<SearchTerm> Terms);

    /// <summary>The highest record id, deleted records included; null for an empty table.</summary>
    Task<int?> MaxIdAsync(CancellationToken ct = default);

    /// <summary>Whether any record, deleted ones included, already holds this enquiry number.</summary>
    Task<bool> EnquiryNoExistsAsync(string enquiryNo, CancellationToken ct = default);

    /// <summary>The admission, tracked and row-locked (UPDLOCK) until the open transaction ends.</summary>
    Task<Admission?> LockAsync(int id, CancellationToken ct = default);

    /// <summary>The admission with its class (read-only).</summary>
    Task<Admission?> GetWithClassAsync(int id, CancellationToken ct = default);

    /// <summary>The admission even when soft-deleted, tracked.</summary>
    Task<Admission?> FindIncludingDeletedAsync(int id, CancellationToken ct = default);

    /// <summary>Active admission records linked to the listed students, newest first.</summary>
    Task<List<Admission>> AdmissionsForStudentsAsync(IReadOnlyCollection<int> studentIds, CancellationToken ct = default);

    /// <summary>Admissions newest first with their class, optionally of one status.</summary>
    Task<List<Admission>> ListWithClassAsync(string? status, CancellationToken ct = default);

    /// <summary>Applicants with a test date (not rejected), latest test first.</summary>
    Task<List<Admission>> TestsAsync(CancellationToken ct = default);

    /// <summary>Applicants with an interview date (not rejected), earliest first.</summary>
    Task<List<Admission>> InterviewsAsync(CancellationToken ct = default);

    /// <summary>Approved applicants, soonest expiry first.</summary>
    Task<List<Admission>> OffersAsync(CancellationToken ct = default);

    Task<(List<Admission> Rows, int Total)> PageApplicationsAsync(ApplicationFilter filter, int skip, int take, CancellationToken ct = default);

    /// <summary>Applications in a stage (null = all), optionally created since a moment.</summary>
    Task<int> CountApplicationsAsync(string? stage, DateTime? createdSince = null, CancellationToken ct = default);

    Task<(List<Admission> Rows, int Total)> PageEnquiriesAsync(EnquiryFilter filter, int skip, int take, CancellationToken ct = default);

    Task<int> CountEnquiryTabAsync(string? tab, DateOnly today, CancellationToken ct = default);

    /// <summary>Enquiries received from <paramref name="from"/> (inclusive) up to <paramref name="to"/> (exclusive, open when null).</summary>
    Task<int> CountReceivedAsync(DateOnly from, DateOnly? to, CancellationToken ct = default);

    /// <summary>Enrolments from <paramref name="from"/> (inclusive) up to <paramref name="to"/> (exclusive, open when null).</summary>
    Task<int> CountEnrolledAsync(DateOnly from, DateOnly? to, CancellationToken ct = default);

    /// <summary>Open enquiries with a campus visit on or after today.</summary>
    Task<int> CountVisitsAsync(DateOnly today, CancellationToken ct = default);

    /// <summary>Removes a soft-deleted admission for good, with its photos and documents.</summary>
    Task PurgeAsync(int id, IReadOnlyCollection<string> photoEntities, CancellationToken ct = default);

    /// <summary>Which of these records have a stored photo of this kind.</summary>
    Task<HashSet<int>> WithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<Photo?> PhotoAsync(string entity, int entityId, CancellationToken ct = default);

    /// <summary>Replaces the photo of this kind on a record.</summary>
    Task ReplacePhotoAsync(Photo photo, CancellationToken ct = default);

    Task<Dictionary<int, string>> StaffNamesAsync(CancellationToken ct = default);

    Task<Staff?> StaffAsync(int id, CancellationToken ct = default);

    Task<List<string>> AcademicYearNamesAsync(CancellationToken ct = default);

    Task<string?> CurrentAcademicYearAsync(CancellationToken ct = default);

    Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default);

    /// <summary>Every class by name and section.</summary>
    Task<List<SchoolClass>> ClassesAsync(CancellationToken ct = default);

    // ---- application documents ----

    /// <summary>The documents (without their data), oldest first.</summary>
    Task<List<ApplicationDocument>> DocumentsAsync(int admissionId, CancellationToken ct = default);

    /// <summary>The documents with their data, for copying to the student.</summary>
    Task<List<ApplicationDocument>> DocumentsWithDataAsync(int admissionId, CancellationToken ct = default);

    Task<int> CountDocumentsAsync(int admissionId, CancellationToken ct = default);

    Task<ApplicationDocument?> FindDocumentAsync(int admissionId, int docId, CancellationToken ct = default);

    void AddDocument(ApplicationDocument document);

    void RemoveDocument(ApplicationDocument document);

    /// <summary>The names of the active, required application documents (Master data).</summary>
    Task<List<string>> RequiredDocumentNamesAsync(CancellationToken ct = default);
}
