using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>School activities (activities) and who takes part (activity_participants).</summary>
public interface IActivityRepository : IRepository<Activity>
{
    /// <summary>Activities matching the filters with class and participants, latest start first, at most 300 (read-only).</summary>
    Task<List<Activity>> ListAsync(string? kind, string? status, int? classId, DateOnly? from, DateOnly? to, CancellationToken ct = default);

    /// <summary>The activity with its class (read-only).</summary>
    Task<Activity?> GetWithClassAsync(int id, CancellationToken ct = default);

    /// <summary>The activity, tracked under a row lock (inside a transaction).</summary>
    Task<Activity?> LockAsync(int id, CancellationToken ct = default);

    Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default);

    /// <summary>The participants with student and class, by first name (read-only).</summary>
    Task<List<ActivityParticipant>> ParticipantsWithStudentAsync(int activityId, CancellationToken ct = default);

    /// <summary>The participants among these students, tracked.</summary>
    Task<List<ActivityParticipant>> ParticipantsAsync(int activityId, IReadOnlyCollection<int> studentIds, CancellationToken ct = default);

    Task<List<int>> ParticipantIdsAsync(int activityId, CancellationToken ct = default);

    Task<int> ParticipantCountAsync(int activityId, CancellationToken ct = default);

    /// <summary>Participants whose attendance has been recorded (status other than registered).</summary>
    Task<int> RecordedCountAsync(int activityId, CancellationToken ct = default);

    /// <summary>One participant with the activity, tracked.</summary>
    Task<ActivityParticipant?> FindParticipantAsync(int activityId, int studentId, CancellationToken ct = default);

    /// <summary>Active students: these ids, or everyone in the class.</summary>
    Task<List<Student>> ActiveStudentsAsync(IReadOnlyCollection<int>? ids, int? classId, CancellationToken ct = default);

    void AddParticipants(IEnumerable<ActivityParticipant> participants);

    void RemoveParticipant(ActivityParticipant participant);

    /// <summary>Students who are going: not absent, consent given or not needed.</summary>
    Task<List<int>> GoingStudentIdsAsync(int activityId, CancellationToken ct = default);

    /// <summary>A student's participations with the activity, latest start first (read-only).</summary>
    Task<List<ActivityParticipant>> ForStudentAsync(int studentId, CancellationToken ct = default);

    /// <summary>Activities not cancelled in the range with participants and their students, latest start first (read-only).</summary>
    Task<List<Activity>> SummaryAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);
}
