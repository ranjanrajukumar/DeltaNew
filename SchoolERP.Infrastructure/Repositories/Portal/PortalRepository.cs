using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;
using AttendanceMark = SchoolERP.Domain.Entities.Attendance;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class PortalRepository(ApplicationDbContext db) : IPortalRepository
{
    private IQueryable<T> Q<T>() where T : class => db.Set<T>().AsNoTracking();

    public Task<List<Student>> StudentsWithClassAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Q<Student>().Include(s => s.SchoolClass).Where(s => ids.Contains(s.Id)).OrderBy(s => s.FirstName).ToListAsync(ct);

    /// <summary>The student's photo from tblStudentImage, as a read-only Photo.</summary>
    public async Task<Photo?> StudentPhotoAsync(int studentId, CancellationToken ct = default)
    {
        var image = await StudentImageLinks.PictureAsync(db, StudentImages.StudentForm, studentId, StudentImages.Photo, ct);
        return image is null ? null : new Photo
        {
            Entity = "student", EntityId = studentId, MimeType = StudentImages.MimeOf(image.Picture), Size = image.Picture.Length,
            Data = image.Picture, UploadedByName = image.UploadedBy, CreatedAt = image.UploadedOn, UpdatedAt = image.UploadedOn,
        };
    }

    public Task<Staff?> StaffAsync(int id, CancellationToken ct = default) => Q<Staff>().FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<LibraryMembership?> LibraryCardAsync(int studentId, CancellationToken ct = default) =>
        Q<LibraryMembership>().FirstOrDefaultAsync(m => m.StudentId == studentId, ct);

    public Task<List<BookIssue>> LoansAsync(int studentId, int limit, CancellationToken ct = default) =>
        Q<BookIssue>().Include(i => i.Book).Where(i => i.StudentId == studentId)
            .OrderByDescending(i => i.IssuedOn).ThenByDescending(i => i.Id).Take(limit).ToListAsync(ct);

    public Task<List<OnlineClass>> OnlineClassesAsync(int classId, DateOnly since, CancellationToken ct = default) =>
        Q<OnlineClass>().Include(c => c.Subject).Where(c => c.ClassId == classId && c.ClassDate >= since)
            .OrderBy(c => c.ClassDate).ThenBy(c => c.StartTime).Take(100).ToListAsync(ct);

    public Task<StudentTransport?> TransportAsync(int studentId, CancellationToken ct = default) =>
        Q<StudentTransport>().Include(t => t.TransportRoute).Include(t => t.TransportStop).FirstOrDefaultAsync(t => t.StudentId == studentId, ct);

    public Task<HostelAllocation?> AllocationAsync(int studentId, CancellationToken ct = default) =>
        Q<HostelAllocation>().Include(a => a.HostelRoom!).ThenInclude(r => r.Hostel)
            .FirstOrDefaultAsync(a => a.StudentId == studentId && a.HostelRoom != null && a.HostelRoom.Hostel != null, ct);

    public Task<List<HostelMeal>> MealsAsync(int hostelId, CancellationToken ct = default) =>
        Q<HostelMeal>().Where(m => m.HostelId == hostelId).OrderBy(m => m.Id).ToListAsync(ct);

    public Task<List<HostelAttendance>> HostelMarksAsync(int studentId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        Q<HostelAttendance>().Where(a => a.StudentId == studentId && a.Date >= from && a.Date <= to).OrderByDescending(a => a.Date).ToListAsync(ct);

    public Task<List<HostelVisitor>> VisitorsAsync(int studentId, int limit, CancellationToken ct = default) =>
        Q<HostelVisitor>().Where(v => v.StudentId == studentId).OrderByDescending(v => v.CheckIn).Take(limit).ToListAsync(ct);

    public Task<List<Message>> MessagesAsync(int studentId, int limit, CancellationToken ct = default) =>
        Q<Message>().Where(m => m.StudentId == studentId).OrderByDescending(m => m.Id).Take(limit).ToListAsync(ct);

    public Task<List<Notice>> NoticesAsync(IReadOnlyCollection<string> audiences, int limit, CancellationToken ct = default) =>
        Q<Notice>().Where(n => audiences.Contains(n.Audience)).OrderByDescending(n => n.Id).Take(limit).ToListAsync(ct);

    public Task<List<AttendanceMark>> AttendanceSinceAsync(int studentId, DateOnly since, CancellationToken ct = default) =>
        Q<AttendanceMark>().Where(a => a.StudentId == studentId && a.Date >= since).ToListAsync(ct);

    public Task<List<AttendanceMark>> AttendanceBetweenAsync(int studentId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        Q<AttendanceMark>().Where(a => a.StudentId == studentId && a.Date >= from && a.Date <= to).OrderByDescending(a => a.Date).ToListAsync(ct);

    public Task<List<Exam>> ExamsAsync(int classId, CancellationToken ct = default) =>
        Q<Exam>().Where(e => e.ClassId == classId).OrderByDescending(e => e.Id).ToListAsync(ct);

    public Task<List<SyllabusTopic>> SyllabusAsync(int classId, CancellationToken ct = default) =>
        Q<SyllabusTopic>().Where(t => t.ClassId == classId).OrderBy(t => t.SubjectId).ThenBy(t => t.Sequence).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<Dictionary<int, string>> SubjectNamesAsync(CancellationToken ct = default) =>
        Q<Subject>().ToDictionaryAsync(s => s.Id, s => s.Name, ct);

    public Task<List<TimetableSlot>> TimetableAsync(int classId, CancellationToken ct = default) =>
        Q<TimetableSlot>().Include(s => s.Subject).Include(s => s.Staff)
            .Where(s => s.ClassId == classId && s.Subject != null).OrderBy(s => s.Day).ThenBy(s => s.Period).ToListAsync(ct);
}
