using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class MessageCenterRepository(ApplicationDbContext db) : Repository<MessageTemplate>(db), IMessageCenterRepository
{
    public Task<List<Message>> HistoryAsync(string? channel, string? status, string? kind, int limit, CancellationToken ct = default)
    {
        var q = Db.Set<Message>().AsNoTracking();
        if (!string.IsNullOrEmpty(channel)) q = q.Where(m => m.Channel == channel);
        if (!string.IsNullOrEmpty(status)) q = q.Where(m => m.Status == status);
        if (!string.IsNullOrEmpty(kind)) q = q.Where(m => m.Kind == kind);
        return q.OrderByDescending(m => m.Id).Take(limit).ToListAsync(ct);
    }

    public Task<List<Student>> ActiveStudentsAsync(int? classId, CancellationToken ct = default)
    {
        var q = Db.Set<Student>().AsNoTracking().Include(s => s.SchoolClass).Where(s => s.Status == "active");
        if (classId is { } c) q = q.Where(s => s.ClassId == c);
        return q.OrderBy(s => s.Id).ToListAsync(ct);
    }

    public async Task<List<Parent>> ParentsOfActiveStudentsAsync(int? classId, CancellationToken ct = default)
    {
        var links = Db.Set<ParentStudent>().AsNoTracking().Include(l => l.Student).ThenInclude(s => s!.SchoolClass)
            .Where(l => l.Student!.Status == "active");
        if (classId is { } c) links = links.Where(l => l.Student!.ClassId == c);
        var rows = await links.OrderBy(l => l.Id).ToListAsync(ct);
        var parentIds = rows.Select(l => l.ParentId).Distinct().ToList();
        var parents = await Db.Set<Parent>().AsNoTracking().Include(p => p.User).Where(p => parentIds.Contains(p.Id)).OrderBy(p => p.Id).ToListAsync(ct);
        foreach (var p in parents) p.ParentStudents = rows.Where(l => l.ParentId == p.Id).ToList();
        return parents;
    }

    public Task<List<Staff>> ActiveStaffAsync(CancellationToken ct = default) =>
        Db.Set<Staff>().AsNoTracking().Where(s => s.Status == "active").OrderBy(s => s.Id).ToListAsync(ct);

    public Task<List<UserGroupMember>> GroupMembersAsync(int groupId, CancellationToken ct = default) =>
        Db.Set<UserGroupMember>().AsNoTracking().Include(m => m.User).Where(m => m.GroupId == groupId && m.User != null).OrderBy(m => m.Id).ToListAsync(ct);

    public Task<List<Student>> StudentsWithClassAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Db.Set<Student>().AsNoTracking().Include(s => s.SchoolClass).Where(s => ids.Contains(s.Id)).OrderBy(s => s.Id).ToListAsync(ct);

    public Task<List<int>> RemindedSinceAsync(IReadOnlyCollection<int> studentIds, DateTime since, CancellationToken ct = default) =>
        Db.Set<Message>().AsNoTracking()
            .Where(m => m.Kind == "fee_reminder" && m.StudentId != null && studentIds.Contains(m.StudentId.Value) && m.Status != "failed" && m.CreatedAt >= since)
            .Select(m => m.StudentId!.Value).Distinct().ToListAsync(ct);
}
