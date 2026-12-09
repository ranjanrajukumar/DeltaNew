using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;
using static SchoolERP.Application.Interfaces.Repositories.IAdmissionRepository;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class AdmissionRepository(ApplicationDbContext db) : Repository<Admission>(db), IAdmissionRepository
{
    /// <summary>Stages in which a family is still being worked with.</summary>
    private static readonly string[] Open = ["enquiry", "applied", "waitlisted", "approved"];
    private static readonly string[] InProcess = ["applied", "waitlisted"];

    private IQueryable<Admission> WithClass => Read.Include(a => a.SchoolClass);

    public async Task<int?> MaxIdAsync(CancellationToken ct = default) =>
        await Set.IgnoreQueryFilters().MaxAsync(a => (int?)a.Id, ct);

    public Task<bool> EnquiryNoExistsAsync(string enquiryNo, CancellationToken ct = default) =>
        Set.IgnoreQueryFilters().AnyAsync(a => a.EnquiryNo == enquiryNo, ct);

    public Task<Admission?> LockAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM admissions WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<Admission?> GetWithClassAsync(int id, CancellationToken ct = default) =>
        WithClass.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Admission?> FindIncludingDeletedAsync(int id, CancellationToken ct = default) =>
        Set.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<List<Admission>> AdmissionsForStudentsAsync(IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        studentIds.Count == 0
            ? Task.FromResult(new List<Admission>())
            : Read.Where(a => a.StudentId != null && studentIds.Contains(a.StudentId.Value))
                .OrderByDescending(a => a.Id).ToListAsync(ct);

    public Task<List<Admission>> ListWithClassAsync(string? status, CancellationToken ct = default) =>
        WithClass.Where(a => status == null || a.Status == status).OrderByDescending(a => a.Id).ToListAsync(ct);

    public Task<List<Admission>> TestsAsync(CancellationToken ct = default) =>
        WithClass.Where(a => a.TestDate != null && a.Status != "rejected").OrderByDescending(a => a.TestDate).ThenByDescending(a => a.Id).ToListAsync(ct);

    public Task<List<Admission>> InterviewsAsync(CancellationToken ct = default) =>
        WithClass.Where(a => a.InterviewDate != null && a.Status != "rejected").OrderBy(a => a.InterviewDate).ThenBy(a => a.InterviewTime).ToListAsync(ct);

    public Task<List<Admission>> OffersAsync(CancellationToken ct = default) =>
        WithClass.Where(a => a.Status == "approved").OrderBy(a => a.OfferExpiry).ThenByDescending(a => a.Id).ToListAsync(ct);

    // ---------------------------------------------------------------- applications

    private static IQueryable<Admission> Stage(IQueryable<Admission> q, string? stage) => stage switch
    {
        "review" => q.Where(a => InProcess.Contains(a.Status) && a.TestDate == null && a.InterviewDate == null),
        "assessment" => q.Where(a => InProcess.Contains(a.Status) && (a.TestDate != null || a.InterviewDate != null)),
        "offer" => q.Where(a => a.Status == "approved"),
        "enrolled" => q.Where(a => a.Status == "enrolled"),
        "draft" => q.Where(a => a.Status == "draft"),
        _ => q.Where(a => a.Status != "enquiry" && a.Status != "draft"),
    };

    private static IQueryable<Admission> Search(IQueryable<Admission> q, IReadOnlyList<SearchTerm> terms, bool withEmail)
    {
        foreach (var t in terms)
        {
            var like = t.Like;
            var number = t.Number ?? -1;
            q = q.Where(a =>
                EF.Functions.Like(a.ApplicantName, like, "\\")
                || EF.Functions.Like(a.EnquiryNo!, like, "\\")
                || EF.Functions.Like(a.GuardianName!, like, "\\")
                || EF.Functions.Like(a.FatherName!, like, "\\")
                || EF.Functions.Like(a.MotherName!, like, "\\")
                || EF.Functions.Like(a.GuardianPhone!, like, "\\")
                || EF.Functions.Like(a.FatherPhone!, like, "\\")
                || EF.Functions.Like(a.MotherPhone!, like, "\\")
                || (withEmail && EF.Functions.Like(a.Email!, like, "\\"))
                || a.Id == number);
        }
        return q;
    }

    public async Task<(List<Admission> Rows, int Total)> PageApplicationsAsync(ApplicationFilter f, int skip, int take, CancellationToken ct = default)
    {
        var q = Stage(Read, f.Tab);
        if (f.ClassId is { } classId) q = q.Where(a => a.ClassId == classId);
        if (f.AcademicYear is { } year) q = q.Where(a => a.AcademicYear == year);
        q = Search(q, f.Terms, withEmail: false);
        var total = await q.CountAsync(ct);
        var rows = await q.Include(a => a.SchoolClass).OrderByDescending(a => a.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (rows, total);
    }

    public Task<int> CountApplicationsAsync(string? stage, DateTime? createdSince = null, CancellationToken ct = default) =>
        Stage(Read, stage).Where(a => createdSince == null || a.CreatedAt >= createdSince).CountAsync(ct);

    // ---------------------------------------------------------------- enquiries

    private IQueryable<Admission> Tab(string? tab, DateOnly today) => tab switch
    {
        "new" => Read.Where(a => a.Status == "enquiry" && (a.FollowUpOn == null || a.FollowUpOn > today)),
        "followup" => Read.Where(a => Open.Contains(a.Status) && a.FollowUpOn <= today),
        "converted" => Read.Where(a => a.Status == "enrolled"),
        "deleted" => Set.IgnoreQueryFilters().AsNoTracking().Where(a => a.DeletedAt != null),
        _ => Read.Where(a => a.Status != "draft"),
    };

    public async Task<(List<Admission> Rows, int Total)> PageEnquiriesAsync(EnquiryFilter f, int skip, int take, CancellationToken ct = default)
    {
        var q = Tab(f.Tab, f.Today);
        if (f.ClassId is { } classId) q = q.Where(a => a.ClassId == classId);
        if (f.Stage is { } stage) q = q.Where(a => a.Status == stage);
        if (f.Source is { } source) q = q.Where(a => a.Source == source);
        if (f.From is { } from) q = q.Where(a => a.EnquiryOn >= from);
        if (f.To is { } to) q = q.Where(a => a.EnquiryOn <= to);
        if (f.Visit) q = q.Where(a => Open.Contains(a.Status) && a.VisitOn >= f.Today);
        q = Search(q, f.Terms, withEmail: true);
        var total = await q.CountAsync(ct);
        var rows = await q.Include(a => a.SchoolClass).OrderByDescending(a => a.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (rows, total);
    }

    public Task<int> CountEnquiryTabAsync(string? tab, DateOnly today, CancellationToken ct = default) => Tab(tab, today).CountAsync(ct);

    public Task<int> CountReceivedAsync(DateOnly from, DateOnly? to, CancellationToken ct = default) =>
        Read.Where(a => a.EnquiryOn >= from && (to == null || a.EnquiryOn < to)).CountAsync(ct);

    public Task<int> CountEnrolledAsync(DateOnly from, DateOnly? to, CancellationToken ct = default) =>
        Read.Where(a => a.Status == "enrolled" && a.EnrolledOn >= from && (to == null || a.EnrolledOn < to)).CountAsync(ct);

    public Task<int> CountVisitsAsync(DateOnly today, CancellationToken ct = default) =>
        Read.Where(a => Open.Contains(a.Status) && a.VisitOn >= today).CountAsync(ct);

    public async Task PurgeAsync(int id, IReadOnlyCollection<string> photoEntities, CancellationToken ct = default)
    {
        await Db.Set<Photo>().IgnoreQueryFilters().Where(p => photoEntities.Contains(p.Entity) && p.EntityId == id).ExecuteDeleteAsync(ct);
        await Db.Set<ApplicationDocument>().IgnoreQueryFilters().Where(d => d.AdmissionId == id).ExecuteDeleteAsync(ct);
        await Set.IgnoreQueryFilters().Where(a => a.Id == id).ExecuteDeleteAsync(ct);
    }

    // ---------------------------------------------------------------- photos, staff, years, classes

    public async Task<HashSet<int>> WithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        ids.Count == 0 ? [] : (await Db.Set<Photo>().Where(p => p.Entity == entity && ids.Contains(p.EntityId)).Select(p => p.EntityId).ToListAsync(ct)).ToHashSet();

    public Task<Photo?> PhotoAsync(string entity, int entityId, CancellationToken ct = default) =>
        Db.Set<Photo>().AsNoTracking().FirstOrDefaultAsync(p => p.Entity == entity && p.EntityId == entityId, ct);

    public async Task ReplacePhotoAsync(Photo photo, CancellationToken ct = default)
    {
        Db.Set<Photo>().RemoveRange(await Db.Set<Photo>().Where(p => p.Entity == photo.Entity && p.EntityId == photo.EntityId).ToListAsync(ct));
        Db.Set<Photo>().Add(photo);
    }

    public async Task<Dictionary<int, string>> StaffNamesAsync(CancellationToken ct = default) =>
        await Db.Set<Staff>().AsNoTracking().ToDictionaryAsync(s => s.Id, s => $"{s.FirstName} {s.LastName}", ct);

    public Task<Staff?> StaffAsync(int id, CancellationToken ct = default) => Db.Set<Staff>().AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<List<string>> AcademicYearNamesAsync(CancellationToken ct = default) =>
        Db.Set<AcademicYear>().Select(y => y.Name).ToListAsync(ct);

    public Task<string?> CurrentAcademicYearAsync(CancellationToken ct = default) =>
        Db.Set<AcademicYear>().Where(y => y.IsCurrent).Select(y => y.Name).FirstOrDefaultAsync(ct);

    public Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default) => Db.Set<SchoolClass>().AnyAsync(c => c.Id == classId, ct);

    public Task<List<SchoolClass>> ClassesAsync(CancellationToken ct = default) =>
        Db.Set<SchoolClass>().AsNoTracking().OrderBy(c => c.Name).ThenBy(c => c.Section).ToListAsync(ct);

    // ---------------------------------------------------------------- documents

    public Task<List<ApplicationDocument>> DocumentsAsync(int admissionId, CancellationToken ct = default) =>
        Db.Set<ApplicationDocument>().AsNoTracking().Where(d => d.AdmissionId == admissionId).OrderBy(d => d.Id)
            .Select(d => new ApplicationDocument
            {
                Id = d.Id, AdmissionId = d.AdmissionId, Title = d.Title, OriginalName = d.OriginalName, MimeType = d.MimeType,
                Size = d.Size, Data = "", CreatedAt = d.CreatedAt,
            })
            .ToListAsync(ct);

    public Task<List<ApplicationDocument>> DocumentsWithDataAsync(int admissionId, CancellationToken ct = default) =>
        Db.Set<ApplicationDocument>().AsNoTracking().Where(d => d.AdmissionId == admissionId).OrderBy(d => d.Id).ToListAsync(ct);

    public Task<int> CountDocumentsAsync(int admissionId, CancellationToken ct = default) =>
        Db.Set<ApplicationDocument>().CountAsync(d => d.AdmissionId == admissionId, ct);

    public Task<ApplicationDocument?> FindDocumentAsync(int admissionId, int docId, CancellationToken ct = default) =>
        Db.Set<ApplicationDocument>().FirstOrDefaultAsync(d => d.Id == docId && d.AdmissionId == admissionId, ct);

    public void AddDocument(ApplicationDocument document) => Db.Set<ApplicationDocument>().Add(document);

    public void RemoveDocument(ApplicationDocument document) => Db.Set<ApplicationDocument>().Remove(document);

    public Task<List<string>> RequiredDocumentNamesAsync(CancellationToken ct = default) =>
        Db.Set<ApplicationDocumentMaster>().Where(m => m.Required && m.Active).Select(m => m.Name).ToListAsync(ct);
}
