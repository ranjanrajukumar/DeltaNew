using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Message templates, sent-message history and the people a broadcast or fee reminder reaches (EF Core).</summary>
public interface IMessageCenterRepository : IRepository<MessageTemplate>
{
    /// <summary>The newest sent messages first, optionally filtered.</summary>
    Task<List<Message>> HistoryAsync(string? channel, string? status, string? kind, int limit, CancellationToken ct = default);

    /// <summary>Active students (optionally of one class) with their class, read-only.</summary>
    Task<List<Student>> ActiveStudentsAsync(int? classId, CancellationToken ct = default);

    /// <summary>
    /// Parent accounts linked to at least one active student (optionally of one class), with their login and only those linked
    /// students and their classes.
    /// </summary>
    Task<List<Parent>> ParentsOfActiveStudentsAsync(int? classId, CancellationToken ct = default);

    Task<List<Staff>> ActiveStaffAsync(CancellationToken ct = default);

    /// <summary>A user group's members with their login.</summary>
    Task<List<UserGroupMember>> GroupMembersAsync(int groupId, CancellationToken ct = default);

    /// <summary>These students with their class, read-only.</summary>
    Task<List<Student>> StudentsWithClassAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Students among these who got a fee reminder (not failed) since the given time.</summary>
    Task<List<int>> RemindedSinceAsync(IReadOnlyCollection<int> studentIds, DateTime since, CancellationToken ct = default);
}
