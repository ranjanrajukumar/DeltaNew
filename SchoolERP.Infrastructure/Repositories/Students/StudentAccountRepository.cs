using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class StudentAccountRepository(ApplicationDbContext db) : Repository<StudentAccount>(db), IStudentAccountRepository
{
    public Task<List<StudentAccount>> ListWithStudentAsync(CancellationToken ct = default) =>
        Read.Include(a => a.User).Include(a => a.Student).ThenInclude(s => s!.SchoolClass)
            .Where(a => a.User != null && a.Student != null)
            .OrderByDescending(a => a.Id).ToListAsync(ct);

    public Task<StudentAccount?> ForUserWithStudentAsync(int userId, CancellationToken ct = default) =>
        Read.Include(a => a.Student).FirstOrDefaultAsync(a => a.UserId == userId && a.Student != null, ct);

    public Task<bool> StudentHasLoginAsync(int studentId, CancellationToken ct = default) => Set.AnyAsync(a => a.StudentId == studentId, ct);
}
