using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class BoardAdminRepository(ApplicationDbContext db) : Repository<BoardAffiliation>(db), IBoardAdminRepository
{
    public Task<List<Board>> BoardsAsync(CancellationToken ct = default) => Db.Set<Board>().AsNoTracking().OrderBy(b => b.Id).ToListAsync(ct);

    public Task<Board?> FindBoardAsync(int id, CancellationToken ct = default) => Db.Set<Board>().FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<bool> BoardExistsAsync(int id, CancellationToken ct = default) => Db.Set<Board>().AnyAsync(b => b.Id == id, ct);

    public async Task<List<(int Id, int? BoardId)>> ClassBoardsAsync(CancellationToken ct = default) =>
        (await Db.Set<SchoolClass>().AsNoTracking().Select(c => new { c.Id, c.BoardId }).ToListAsync(ct)).Select(c => (c.Id, c.BoardId)).ToList();

    public Task<int> ClassCountAsync(int boardId, CancellationToken ct = default) => Db.Set<SchoolClass>().CountAsync(c => c.BoardId == boardId, ct);

    public Task<List<int?>> ActiveStudentClassIdsAsync(CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking().Where(s => s.Status == "active").Select(s => s.ClassId).ToListAsync(ct);

    public Task<List<int>> ExamClassIdsAsync(CancellationToken ct = default) => Db.Set<Exam>().AsNoTracking().Select(e => e.ClassId).ToListAsync(ct);

    public Task<List<int>> TimetableSlotClassIdsAsync(CancellationToken ct = default) =>
        Db.Set<TimetableSlot>().AsNoTracking().Select(t => t.ClassId).ToListAsync(ct);

    public async Task<List<(int BoardId, string Status)>> RegistrationStatusesAsync(CancellationToken ct = default) =>
        (await Db.Set<StudentBoardRegistration>().AsNoTracking().Select(r => new { r.BoardId, r.Status }).ToListAsync(ct))
            .Select(r => (r.BoardId, r.Status)).ToList();

    public Task<SchoolClass?> ClassAsync(int id, CancellationToken ct = default) =>
        Db.Set<SchoolClass>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<List<Student>> ActiveStudentsOfClassAsync(int classId, CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking().Where(s => s.ClassId == classId && s.Status == "active")
            .OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ToListAsync(ct);

    public Task<List<StudentBoardRegistration>> RegistrationsAsync(int boardId, IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        Db.Set<StudentBoardRegistration>().AsNoTracking().Where(r => r.BoardId == boardId && studentIds.Contains(r.StudentId)).ToListAsync(ct);

    public Task<Student?> StudentWithClassAsync(int id, CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking().Include(s => s.SchoolClass).FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<StudentBoardRegistration?> FindRegistrationAsync(int studentId, int boardId, CancellationToken ct = default) =>
        Db.Set<StudentBoardRegistration>().FirstOrDefaultAsync(r => r.StudentId == studentId && r.BoardId == boardId, ct);

    public void AddRegistration(StudentBoardRegistration registration) => Db.Set<StudentBoardRegistration>().Add(registration);
}
