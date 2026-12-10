using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class StudentImageRepository(ApplicationDbContext db) : IStudentImageRepository
{
    private DbSet<StudentImage> Set => db.Set<StudentImage>();

    private IQueryable<StudentImage> Of(string form, int ownerId) => Set.Where(i => i.FormName == form && i.StudentId == ownerId);

    private static readonly string[] Pictures = StudentImages.PictureCategories;

    /// <summary>A file without its bytes (deleted rows left out): its size and first bytes (for the type) come from SQL, so the file is never loaded.</summary>
    private sealed class InfoRow
    {
        public int IdCode { get; set; }
        public int StudentId { get; set; }
        public string FormName { get; set; } = null!;
        public string Category { get; set; } = null!;
        public int? MasterId { get; set; }
        public DateTime UploadedOn { get; set; }
        public string? UploadedBy { get; set; }
        public int Size { get; set; }
        public byte[]? Head { get; set; }
    }

    private IQueryable<InfoRow> Infos => db.Database.SqlQueryRaw<InfoRow>(
        "SELECT IdCode, StudentId, FormName, Category, MasterId, UploadedOn, UploadedBy, " +
        "CAST(DATALENGTH(Picture) AS int) AS Size, CAST(SUBSTRING(Picture, 1, 12) AS varbinary(12)) AS Head FROM tblStudentImage WHERE delstatus = 0");

    private IQueryable<InfoRow> InfosOf(string form, int ownerId) => Infos.Where(i => i.FormName == form && i.StudentId == ownerId);

    private static async Task<List<StudentImageInfo>> InfoAsync(IQueryable<InfoRow> query, CancellationToken ct) =>
        (await query.ToListAsync(ct)).Select(r => new StudentImageInfo(r.IdCode, r.StudentId, r.FormName, r.Category, r.MasterId, r.Size,
            StudentImages.MimeOf(r.Head ?? []), r.UploadedOn, r.UploadedBy)).ToList();

    public Task<StudentImage?> PictureAsync(string form, int ownerId, string category, CancellationToken ct = default) =>
        StudentImageLinks.PictureAsync(db, form, ownerId, category, ct);

    public Task<StudentImage?> OwnPictureAsync(string form, int ownerId, string category, CancellationToken ct = default) =>
        Of(form, ownerId).AsNoTracking().Where(i => i.Category == category).OrderByDescending(i => i.IdCode).FirstOrDefaultAsync(ct);

    public Task<List<StudentImage>> LinkedPicturesTrackedAsync(string form, int ownerId, string category, CancellationToken ct = default) =>
        StudentImageLinks.Linked(db, form, ownerId, category).ToListAsync(ct);

    public Task<HashSet<int>> OwnersWithPictureAsync(string form, string category, IReadOnlyCollection<int> ownerIds, CancellationToken ct = default) =>
        StudentImageLinks.OwnersAsync(db, form, category, ownerIds, ct);

    public Task<List<StudentImage>> ListTrackedAsync(string form, int ownerId, IReadOnlyCollection<string>? categories, CancellationToken ct = default) =>
        Of(form, ownerId).Where(i => categories == null || categories.Contains(i.Category)).ToListAsync(ct);

    public Task<List<StudentImageInfo>> DocumentsAsync(string form, int ownerId, CancellationToken ct = default) =>
        InfoAsync(InfosOf(form, ownerId).Where(i => !Pictures.Contains(i.Category)).OrderBy(i => i.IdCode), ct);

    public Task<List<StudentImageInfo>> ListAsync(string form, int ownerId, bool? pictures, CancellationToken ct = default) =>
        InfoAsync(InfosOf(form, ownerId)
            .Where(i => pictures == null || (pictures == true ? Pictures.Contains(i.Category) : !Pictures.Contains(i.Category)))
            .OrderByDescending(i => i.IdCode), ct);

    public Task<List<StudentImage>> DocumentsWithDataAsync(string form, int ownerId, CancellationToken ct = default) =>
        Of(form, ownerId).AsNoTracking().Where(i => !Pictures.Contains(i.Category)).OrderBy(i => i.IdCode).ToListAsync(ct);

    public Task<int> CountDocumentsAsync(string form, int ownerId, CancellationToken ct = default) =>
        Of(form, ownerId).CountAsync(i => !Pictures.Contains(i.Category), ct);

    public Task<StudentImage?> FindAsync(string form, int ownerId, int idCode, CancellationToken ct = default) =>
        Of(form, ownerId).FirstOrDefaultAsync(i => i.IdCode == idCode, ct);

    public Task<StudentImage?> FindAsync(int idCode, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(i => i.IdCode == idCode, ct);

    public async Task<int?> MasterIdAsync(string listKey, string name, CancellationToken ct = default)
    {
        var table = MasterTables.For(listKey);
        if (table.Key is null) return null;
        var clean = name.Trim();
        return await db.Set<MasterItem>()
            .Where(m => m.MasterType!.Key == listKey && m.Name == clean)
            .Select(m => (int?)m.Id).FirstOrDefaultAsync(ct);
    }

    public Task DeleteAllAsync(string form, int ownerId, CancellationToken ct = default) => Of(form, ownerId).ExecuteDeleteAsync(ct);

    public void Add(StudentImage image) => Set.Add(image);

    public void Remove(StudentImage image) => Set.Remove(image);

    public void RemoveRange(IEnumerable<StudentImage> images) => Set.RemoveRange(images);
}
