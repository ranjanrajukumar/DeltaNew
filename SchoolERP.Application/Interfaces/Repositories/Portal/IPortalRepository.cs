using SchoolERP.Domain.Entities;
using AttendanceMark = SchoolERP.Domain.Entities.Attendance;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>What the parent and student portal reads about one child (all read-only).</summary>
public interface IPortalRepository
{
    /// <summary>The students with their class, by first name.</summary>
    Task<List<Student>> StudentsWithClassAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<Photo?> StudentPhotoAsync(int studentId, CancellationToken ct = default);

    Task<Staff?> StaffAsync(int id, CancellationToken ct = default);

    Task<LibraryMembership?> LibraryCardAsync(int studentId, CancellationToken ct = default);

    /// <summary>The student's loans with the book, latest first, at most <paramref name="limit"/>.</summary>
    Task<List<BookIssue>> LoansAsync(int studentId, int limit, CancellationToken ct = default);

    /// <summary>The class's online classes on or after the day, by date and start time, at most 100.</summary>
    Task<List<OnlineClass>> OnlineClassesAsync(int classId, DateOnly since, CancellationToken ct = default);

    /// <summary>The student's transport row with its route and stop.</summary>
    Task<StudentTransport?> TransportAsync(int studentId, CancellationToken ct = default);

    /// <summary>The student's hostel allocation with the room and hostel (only when both still exist).</summary>
    Task<HostelAllocation?> AllocationAsync(int studentId, CancellationToken ct = default);

    Task<List<HostelMeal>> MealsAsync(int hostelId, CancellationToken ct = default);

    /// <summary>The student's roll-call marks between the days, newest first.</summary>
    Task<List<HostelAttendance>> HostelMarksAsync(int studentId, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>The student's latest visitors by check-in, at most <paramref name="limit"/>.</summary>
    Task<List<HostelVisitor>> VisitorsAsync(int studentId, int limit, CancellationToken ct = default);

    /// <summary>Messages sent about the student, newest first, at most <paramref name="limit"/>.</summary>
    Task<List<Message>> MessagesAsync(int studentId, int limit, CancellationToken ct = default);

    /// <summary>Notices for these audiences, newest first, at most <paramref name="limit"/>.</summary>
    Task<List<Notice>> NoticesAsync(IReadOnlyCollection<string> audiences, int limit, CancellationToken ct = default);

    /// <summary>The student's attendance marks since the day (status only matters).</summary>
    Task<List<AttendanceMark>> AttendanceSinceAsync(int studentId, DateOnly since, CancellationToken ct = default);

    /// <summary>The student's attendance marks between the days, newest first.</summary>
    Task<List<AttendanceMark>> AttendanceBetweenAsync(int studentId, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>The class's exams, newest first.</summary>
    Task<List<Exam>> ExamsAsync(int classId, CancellationToken ct = default);

    /// <summary>The class's syllabus topics by subject, sequence and id.</summary>
    Task<List<SyllabusTopic>> SyllabusAsync(int classId, CancellationToken ct = default);

    Task<Dictionary<int, string>> SubjectNamesAsync(CancellationToken ct = default);

    /// <summary>The class's timetable with subject and teacher, by day and period.</summary>
    Task<List<TimetableSlot>> TimetableAsync(int classId, CancellationToken ct = default);
}
