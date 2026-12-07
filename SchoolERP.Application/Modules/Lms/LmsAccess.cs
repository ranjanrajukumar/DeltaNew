using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <summary>
/// Who may manage a course, who is enrolled, reading stored attachments and telling enrolled families about new content
/// (the Node app's lms.shared.js). Shared by the LMS services of one request.
/// </summary>
public sealed class LmsAccess(ILmsCourseRepository courses, ICurrentUser user, IStudentLeaveService leaves, IPushService push, LmsFileStore files)
{
    public const string PortalUrl = "/portal?tab=LMS";

    /// <summary>Admins manage every course; a teacher manages courses of a class they are class teacher of, or of a subject they teach there.</summary>
    public async Task<bool> MayManageAsync(int classId, int subjectId, CancellationToken ct)
    {
        if (user.Role == "admin") return true;
        if (user.Role != "teacher" || user.StaffId is not ({ } staffId and not 0)) return false;
        return await courses.IsClassTeacherAsync(classId, staffId, ct) || await courses.TeachesAsync(classId, subjectId, staffId, ct);
    }

    /// <summary>The course (tracked), or 404 "Course not found"; 403 with <paramref name="denied"/> when the user may not manage it.</summary>
    public async Task<LmsCourse> ManagedCourseAsync(int courseId, CancellationToken ct, string denied = "You cannot manage this course")
    {
        var course = await courses.FindAsync(courseId, ct) ?? throw HttpException.NotFound("Course not found");
        if (!await MayManageAsync(course.ClassId, course.SubjectId, ct)) throw HttpException.Forbidden(denied);
        return course;
    }

    /// <summary>An active student of the course's class with an active enrollment.</summary>
    public async Task<bool> IsEnrolledAsync(Student student, int courseId, CancellationToken ct)
    {
        var classId = await courses.ClassIdOfAsync(courseId, ct);
        if (classId is null || student.Status != "active" || classId != student.ClassId) return false;
        return await courses.IsEnrolledAsync(student.Id, courseId, ct);
    }

    /// <summary>The bytes from the file store, or from the legacy base64 column; null when there is no file.</summary>
    public async Task<byte[]?> ReadAttachmentAsync(string? key, string? data, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(key)) return await files.GetAsync(key, ct);
        if (!string.IsNullOrEmpty(data)) return Convert.FromBase64String(data);
        return null;
    }

    /// <summary>Notifies the families (parents and the student's own login) of every actively enrolled student.</summary>
    public async Task NotifyCourseStudentsAsync(int courseId, string title, string body, CancellationToken ct)
    {
        var ids = new List<int?>();
        foreach (var studentId in await courses.ActiveEnrollmentStudentIdsAsync(courseId, ct))
            ids.AddRange(await leaves.FamilyUserIdsAsync(studentId, ct));
        await push.NotifyUsersAsync(ids, title, body, PortalUrl, ct);
    }

    /// <summary>Notifies one student's family.</summary>
    public async Task NotifyFamilyAsync(int studentId, string title, string body, CancellationToken ct) =>
        await push.NotifyUsersAsync(await leaves.FamilyUserIdsAsync(studentId, ct), title, body, PortalUrl, ct);
}
