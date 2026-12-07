using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class FeeRepository(ApplicationDbContext db) : Repository<Fee>(db), IFeeRepository
{
    public Task<List<int>> StudentsBilledForAsync(string title, IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        Set.Where(f => f.Title == title && studentIds.Contains(f.StudentId)).Select(f => f.StudentId).ToListAsync(ct);

    public Task<List<FeeStructure>> StructureOfClassAsync(int classId, CancellationToken ct = default) =>
        Db.Set<FeeStructure>().AsNoTracking().Where(f => f.ClassId == classId).ToListAsync(ct);

    public Task<List<Fee>> ListWithStudentAsync(int? studentId, int? classId, CancellationToken ct = default) =>
        Read.Include(f => f.Student)
            .Where(f => f.Student != null
                && (studentId == null || f.StudentId == studentId)
                && (classId == null || f.Student.ClassId == classId))
            .OrderByDescending(f => f.Id)
            .ToListAsync(ct);

    public Task<Fee?> LockAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM fees WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<bool> HasPaymentsAsync(int feeId, CancellationToken ct = default) =>
        Db.Set<Payment>().AnyAsync(p => p.FeeId == feeId, ct);

    public Task<List<Fee>> LockOverdueUnsettledAsync(DateOnly today, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM fees WITH (UPDLOCK, ROWLOCK) WHERE due_date < {today} AND paid_amount < amount").ToListAsync(ct);

    public Task<List<int>> FeesFinedForAsync(string reason, IReadOnlyCollection<int> feeIds, CancellationToken ct = default) =>
        Db.Set<FeeAdjustment>().Where(a => a.Kind == "fine" && a.Reason == reason && feeIds.Contains(a.FeeId)).Select(a => a.FeeId).ToListAsync(ct);

    public Task<List<FeeAdjustment>> AdjustmentsAsync(int? feeId, CancellationToken ct = default) =>
        Db.Set<FeeAdjustment>().AsNoTracking().Where(a => feeId == null || a.FeeId == feeId).OrderByDescending(a => a.Id).ToListAsync(ct);

    public void AddAdjustment(FeeAdjustment adjustment) => Db.Set<FeeAdjustment>().Add(adjustment);

    public Task<List<int>> ActiveStudentIdsAsync(int classId, CancellationToken ct = default) =>
        Db.Set<Student>().Where(s => s.ClassId == classId && s.Status == "active").Select(s => s.Id).ToListAsync(ct);

    public Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default) =>
        Db.Set<SchoolClass>().AnyAsync(c => c.Id == classId, ct);

    public Task<List<FeeStructure>> StructureItemsAsync(int classId, int? structureId, CancellationToken ct = default) =>
        Db.Set<FeeStructure>().AsNoTracking().Where(f => f.ClassId == classId && (structureId == null || f.Id == structureId)).ToListAsync(ct);

    public Task<bool> StructureHasTitleAsync(int classId, string title, CancellationToken ct = default) =>
        Db.Set<FeeStructure>().AnyAsync(f => f.ClassId == classId && f.Title == title, ct);

    public void AddStructure(FeeStructure item) => Db.Set<FeeStructure>().Add(item);

    public Task<List<FeeStructure>> StructuresWithClassAsync(CancellationToken ct = default) =>
        Db.Set<FeeStructure>().AsNoTracking().Include(f => f.SchoolClass).OrderBy(f => f.ClassId).ThenBy(f => f.Id).ToListAsync(ct);
}
