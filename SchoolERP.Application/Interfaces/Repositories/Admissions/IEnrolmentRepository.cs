using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>
/// What enrolling an applicant touches outside admissions: the student's login, electives, activities, transport, hostel and
/// fee groups (EF Core). Used by the admission choices until those modules are ported with their own repositories.
/// </summary>
public interface IEnrolmentRepository
{
    // electives
    Task<List<ClassSubject>> ClassSubjectsWithSubjectAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    // activities
    Task<List<Activity>> ActivitiesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    Task<Activity?> LockActivityAsync(int id, CancellationToken ct = default);
    Task<List<int>> ParticipantIdsAsync(int activityId, CancellationToken ct = default);
    void AddParticipant(ActivityParticipant participant);

    // transport
    Task<TransportRoute?> RouteAsync(int id, CancellationToken ct = default);
    Task<TransportStop?> StopAsync(int id, CancellationToken ct = default);

    // hostel
    /// <summary>The room with its hostel (read-only).</summary>
    Task<HostelRoom?> RoomWithHostelAsync(int id, CancellationToken ct = default);

    // fee groups and structures
    Task<FeeGroup?> FeeGroupAsync(int id, CancellationToken ct = default);
    Task<List<FeeGroupItem>> FeeGroupItemsAsync(int groupId, CancellationToken ct = default);
    /// <summary>A class's fee structure, oldest item first.</summary>
    Task<List<FeeStructure>> StructureAsync(int classId, CancellationToken ct = default);
}
