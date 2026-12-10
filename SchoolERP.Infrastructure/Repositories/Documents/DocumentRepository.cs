using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class DocumentRepository(ApplicationDbContext db) : Repository<DocumentRequest>(db), IDocumentRepository
{
    private DbSet<DocumentTemplate> Templates => Db.Set<DocumentTemplate>();

    public Task<List<DocumentRequest>> ListAsync(string? status, string? type, int? studentId, CancellationToken ct = default) =>
        Read.Include(r => r.Student)
            .Where(r => (status == null || r.Status == status) && (type == null || r.Type == type) && (studentId == null || r.StudentId == studentId))
            .OrderByDescending(r => r.Id).ToListAsync(ct);

    public Task<bool> OpenRequestExistsAsync(int studentId, string type, CancellationToken ct = default) =>
        Set.AnyAsync(r => r.StudentId == studentId && r.Type == type && r.Status == "requested", ct);

    public Task<DocumentRequest?> LockAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM document_requests WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<Student?> StudentWithClassAsync(int id, CancellationToken ct = default) =>
        Db.Set<Student>().Include(s => s.SchoolClass).FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<string?> CurrentYearAsync(CancellationToken ct = default) =>
        Db.Set<AcademicYear>().Where(y => y.IsCurrent).Select(y => y.Name).FirstOrDefaultAsync(ct);

    public async Task<List<(decimal Amount, decimal Paid)>> FeesAsync(int studentId, CancellationToken ct = default) =>
        (await Db.Set<Fee>().Where(f => f.StudentId == studentId).Select(f => new { f.Amount, f.PaidAmount }).ToListAsync(ct))
        .Select(f => (f.Amount, f.PaidAmount)).ToList();

    public Task<List<DocumentTemplate>> TemplatesAsync(CancellationToken ct = default) => Templates.AsNoTracking().ToListAsync(ct);

    public Task<DocumentTemplate?> FindTemplateAsync(string type, CancellationToken ct = default) => Templates.FirstOrDefaultAsync(t => t.Type == type, ct);

    public void AddTemplate(DocumentTemplate template) => Templates.Add(template);

    public void RemoveTemplate(DocumentTemplate template) => Templates.Remove(template);

    public Task<List<Student>> CardStudentsAsync(int? classId, int? studentId, CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking().Include(s => s.SchoolClass)
            .Where(s => s.Status == "active" && (classId == null || s.ClassId == classId) && (studentId == null || s.Id == studentId))
            .OrderBy(s => s.ClassId).ThenBy(s => s.FirstName).ToListAsync(ct);

    public Task<List<Staff>> CardStaffAsync(int? staffId, int? departmentId, CancellationToken ct = default) =>
        Db.Set<Staff>().AsNoTracking().Include(s => s.Department)
            .Where(s => s.Status == "active" && (staffId == null || s.Id == staffId) && (departmentId == null || s.DepartmentId == departmentId))
            .OrderBy(s => s.FirstName).ToListAsync(ct);

    public async Task<HashSet<int>> WithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        StudentImages.PhotoKinds.TryGetValue(entity, out var kind)
            ? await StudentImageLinks.OwnersAsync(Db, kind.Form, kind.Category, ids, ct)
            : (await Db.Set<Photo>().Where(p => p.Entity == entity && ids.Contains(p.EntityId)).Select(p => p.EntityId).ToListAsync(ct)).ToHashSet();
}
