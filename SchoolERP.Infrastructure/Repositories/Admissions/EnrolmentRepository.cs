using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class EnrolmentRepository(ApplicationDbContext db) : IEnrolmentRepository
{
    public Task<List<ClassSubject>> ClassSubjectsWithSubjectAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        db.Set<ClassSubject>().AsNoTracking().Include(c => c.Subject).Where(c => ids.Contains(c.Id)).ToListAsync(ct);

    public Task<List<Activity>> ActivitiesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        db.Set<Activity>().AsNoTracking().Where(a => ids.Contains(a.Id)).ToListAsync(ct);

    public Task<Activity?> LockActivityAsync(int id, CancellationToken ct = default) =>
        db.Set<Activity>().FromSql($"SELECT * FROM activities WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<List<int>> ParticipantIdsAsync(int activityId, CancellationToken ct = default) =>
        db.Set<ActivityParticipant>().Where(p => p.ActivityId == activityId).Select(p => p.StudentId).ToListAsync(ct);

    public void AddParticipant(ActivityParticipant participant) => db.Set<ActivityParticipant>().Add(participant);

    public Task<TransportRoute?> RouteAsync(int id, CancellationToken ct = default) =>
        db.Set<TransportRoute>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<TransportStop?> StopAsync(int id, CancellationToken ct = default) =>
        db.Set<TransportStop>().AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<HostelRoom?> RoomWithHostelAsync(int id, CancellationToken ct = default) =>
        db.Set<HostelRoom>().AsNoTracking().Include(r => r.Hostel).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<FeeGroup?> FeeGroupAsync(int id, CancellationToken ct = default) => db.Set<FeeGroup>().AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);

    public Task<List<FeeGroupItem>> FeeGroupItemsAsync(int groupId, CancellationToken ct = default) =>
        db.Set<FeeGroupItem>().AsNoTracking().Where(i => i.GroupId == groupId).OrderBy(i => i.Id).ToListAsync(ct);

    public Task<List<FeeStructure>> StructureAsync(int classId, CancellationToken ct = default) =>
        db.Set<FeeStructure>().AsNoTracking().Where(f => f.ClassId == classId).OrderBy(f => f.Id).ToListAsync(ct);
}
