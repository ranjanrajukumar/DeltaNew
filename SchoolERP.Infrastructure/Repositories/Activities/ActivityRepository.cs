using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class ActivityRepository(ApplicationDbContext db) : Repository<Activity>(db), IActivityRepository
{
    private DbSet<ActivityParticipant> Participants => Db.Set<ActivityParticipant>();

    public Task<List<Activity>> ListAsync(string? kind, string? status, int? classId, DateOnly? from, DateOnly? to, CancellationToken ct = default) =>
        Read.Include(a => a.SchoolClass).Include(a => a.ActivityParticipants)
            .Where(a => (kind == null || a.Kind == kind) && (status == null || a.Status == status) && (classId == null || a.ClassId == classId)
                && (from == null || a.EndDate >= from) && (to == null || a.StartDate <= to))
            .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id).Take(300).AsSplitQuery().ToListAsync(ct);

    public Task<Activity?> GetWithClassAsync(int id, CancellationToken ct = default) =>
        Read.Include(a => a.SchoolClass).FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Activity?> LockAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM activities WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default) => Db.Set<SchoolClass>().AnyAsync(c => c.Id == classId, ct);

    public Task<List<ActivityParticipant>> ParticipantsWithStudentAsync(int activityId, CancellationToken ct = default) =>
        Participants.AsNoTracking().Include(p => p.Student!).ThenInclude(s => s.SchoolClass)
            .Where(p => p.ActivityId == activityId && p.Student != null).OrderBy(p => p.Student!.FirstName).ToListAsync(ct);

    public Task<List<ActivityParticipant>> ParticipantsAsync(int activityId, IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        Participants.Where(p => p.ActivityId == activityId && studentIds.Contains(p.StudentId)).ToListAsync(ct);

    public Task<List<int>> ParticipantIdsAsync(int activityId, CancellationToken ct = default) =>
        Participants.Where(p => p.ActivityId == activityId).Select(p => p.StudentId).ToListAsync(ct);

    public Task<int> ParticipantCountAsync(int activityId, CancellationToken ct = default) => Participants.CountAsync(p => p.ActivityId == activityId, ct);

    public Task<int> RecordedCountAsync(int activityId, CancellationToken ct = default) =>
        Participants.CountAsync(p => p.ActivityId == activityId && p.Status != "registered", ct);

    public Task<ActivityParticipant?> FindParticipantAsync(int activityId, int studentId, CancellationToken ct = default) =>
        Participants.Include(p => p.Activity).FirstOrDefaultAsync(p => p.ActivityId == activityId && p.StudentId == studentId, ct);

    public Task<List<Student>> ActiveStudentsAsync(IReadOnlyCollection<int>? ids, int? classId, CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking()
            .Where(s => s.Status == "active" && (ids != null ? ids.Contains(s.Id) : s.ClassId == classId)).ToListAsync(ct);

    public void AddParticipants(IEnumerable<ActivityParticipant> participants) => Participants.AddRange(participants);

    public void RemoveParticipant(ActivityParticipant participant) => Participants.Remove(participant);

    public Task<List<int>> GoingStudentIdsAsync(int activityId, CancellationToken ct = default) =>
        Participants.Where(p => p.ActivityId == activityId && p.Status != "absent" && (p.Consent == "not_required" || p.Consent == "given"))
            .OrderBy(p => p.Id).Select(p => p.StudentId).ToListAsync(ct);

    public Task<List<ActivityParticipant>> ForStudentAsync(int studentId, CancellationToken ct = default) =>
        Participants.AsNoTracking().Include(p => p.Activity)
            .Where(p => p.StudentId == studentId && p.Activity != null).OrderByDescending(p => p.Activity!.StartDate).ToListAsync(ct);

    public Task<List<Activity>> SummaryAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default) =>
        Read.Include(a => a.ActivityParticipants.Where(p => p.Student != null)).ThenInclude(p => p.Student)
            .Where(a => a.Status != "cancelled" && (from == null || a.EndDate >= from) && (to == null || a.StartDate <= to))
            .OrderByDescending(a => a.StartDate).AsSplitQuery().ToListAsync(ct);
}
