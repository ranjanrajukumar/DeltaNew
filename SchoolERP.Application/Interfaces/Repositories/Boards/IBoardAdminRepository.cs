using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Board administration: affiliation records, per-board figures and students' board registrations (EF Core).</summary>
public interface IBoardAdminRepository : IRepository<BoardAffiliation>
{
    /// <summary>Every board by id, read-only.</summary>
    Task<List<Board>> BoardsAsync(CancellationToken ct = default);

    /// <summary>A board by id, tracked.</summary>
    Task<Board?> FindBoardAsync(int id, CancellationToken ct = default);

    Task<bool> BoardExistsAsync(int id, CancellationToken ct = default);

    /// <summary>Every class as (id, boardId).</summary>
    Task<List<(int Id, int? BoardId)>> ClassBoardsAsync(CancellationToken ct = default);

    Task<int> ClassCountAsync(int boardId, CancellationToken ct = default);

    /// <summary>The class of every active student.</summary>
    Task<List<int?>> ActiveStudentClassIdsAsync(CancellationToken ct = default);

    /// <summary>The class of every exam.</summary>
    Task<List<int>> ExamClassIdsAsync(CancellationToken ct = default);

    /// <summary>The class of every timetable period.</summary>
    Task<List<int>> TimetableSlotClassIdsAsync(CancellationToken ct = default);

    /// <summary>Every board registration as (boardId, status).</summary>
    Task<List<(int BoardId, string Status)>> RegistrationStatusesAsync(CancellationToken ct = default);

    Task<SchoolClass?> ClassAsync(int id, CancellationToken ct = default);

    /// <summary>A class's active students by first then last name.</summary>
    Task<List<Student>> ActiveStudentsOfClassAsync(int classId, CancellationToken ct = default);

    Task<List<StudentBoardRegistration>> RegistrationsAsync(int boardId, IReadOnlyCollection<int> studentIds, CancellationToken ct = default);

    /// <summary>A student with their class, read-only.</summary>
    Task<Student?> StudentWithClassAsync(int id, CancellationToken ct = default);

    /// <summary>One student's registration with one board, tracked.</summary>
    Task<StudentBoardRegistration?> FindRegistrationAsync(int studentId, int boardId, CancellationToken ct = default);

    void AddRegistration(StudentBoardRegistration registration);
}
