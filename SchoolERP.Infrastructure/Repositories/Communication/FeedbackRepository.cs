using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class FeedbackRepository(ApplicationDbContext db) : Repository<Feedback>(db), IFeedbackRepository
{
    private IQueryable<Feedback> Detailed(IQueryable<Feedback> q) =>
        q.Include(f => f.Student!).ThenInclude(s => s.SchoolClass).Include(f => f.FeedbackLogs).AsSplitQuery();

    public async Task<int?> MaxIdAsync(CancellationToken ct = default) => await Set.MaxAsync(f => (int?)f.Id, ct);

    public Task<bool> TicketExistsAsync(string ticketNo, CancellationToken ct = default) => Set.AnyAsync(f => f.TicketNo == ticketNo, ct);

    public Task<Feedback?> WithDetailAsync(int id, CancellationToken ct = default) => Detailed(Set).FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<List<Feedback>> ListAsync(bool admin, int userId, string? kind, string? status, CancellationToken ct = default) =>
        Detailed(Read)
            .Where(f => (admin || f.SubmittedByUserId == userId || (f.Kind == "grievance" && f.Level == 1))
                && (kind == null || f.Kind == kind) && (status == null || f.Status == status))
            .OrderByDescending(f => f.Id).Take(500).ToListAsync(ct);

    public Task<List<Feedback>> OwnAsync(int userId, int? studentId, CancellationToken ct = default) =>
        Detailed(Read).Where(f => f.SubmittedByUserId == userId && (studentId == null || f.StudentId == studentId))
            .OrderByDescending(f => f.Id).Take(100).ToListAsync(ct);

    public Task<List<Feedback>> StaleGrievancesAsync(DateTime cutoff, CancellationToken ct = default) =>
        Set.Where(f => f.Kind == "grievance" && (f.Status == "open" || f.Status == "in_progress") && f.Level < 3 && f.LastActionOn < cutoff)
            .ToListAsync(ct);

    public void AddLog(FeedbackLog log) => Db.Set<FeedbackLog>().Add(log);

    public Task<int?> ClassTeacherOfStudentAsync(int studentId, CancellationToken ct = default) =>
        Db.Set<Student>().Where(s => s.Id == studentId && s.SchoolClass != null).Select(s => s.SchoolClass!.ClassTeacherId).FirstOrDefaultAsync(ct);

    public Task<int?> StaffIdOfUserAsync(int userId, CancellationToken ct = default) =>
        Db.Set<User>().Where(u => u.Id == userId).Select(u => u.StaffId).FirstOrDefaultAsync(ct);

    public async Task<int?> DepartmentHeadOfStaffAsync(int staffId, CancellationToken ct = default)
    {
        var departmentId = await Db.Set<Staff>().Where(s => s.Id == staffId).Select(s => s.DepartmentId).FirstOrDefaultAsync(ct);
        return departmentId is null ? null
            : await Db.Set<Department>().Where(d => d.Id == departmentId).Select(d => d.HeadStaffId).FirstOrDefaultAsync(ct);
    }

    public async Task<int?> UserIdOfStaffAsync(int staffId, CancellationToken ct = default) =>
        await Db.Set<User>().Where(u => u.StaffId == staffId).Select(u => (int?)u.Id).FirstOrDefaultAsync(ct);
}
