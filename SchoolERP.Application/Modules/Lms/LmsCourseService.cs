using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <inheritdoc cref="ILmsCourseService"/>
public sealed partial class LmsCourseService(
    LmsAccess access, ILmsCourseRepository courses, ILmsModuleRepository modules, ILmsLessonRepository lessons, ILmsMaterialRepository materials,
    ILmsAssignmentRepository assignments, ILmsQuizRepository quizzes, IRepository<LmsTag> tags, LmsFileStore files, ICurrentUser user,
    IUnitOfWork unitOfWork) : ILmsCourseService
{
    private const int MaxTags = 10;
    private const int MaxBannerChars = 280000; // about 200 KB of image once base64 is undone

    [GeneratedRegex(@"^data:image/(png|jpeg|webp);base64,[A-Za-z0-9+/=]+\z")]
    private static partial Regex BannerPattern();

    // ---------------------------------------------------------------- courses

    public async Task<List<LmsCourseListItemDto>> ListCoursesAsync(CancellationToken ct = default)
    {
        var rows = await courses.ListWithNamesAsync(ct);
        if (user.Role == "teacher")
        {
            if (user.StaffId is not ({ } staffId and not 0)) return [];
            var owned = (await courses.TeachingLinksAsync(staffId, ct)).Select(x => (x.ClassId, x.SubjectId)).ToHashSet();
            var classIds = (await courses.ClassTeacherClassIdsAsync(staffId, ct)).ToHashSet();
            rows = rows.Where(c => owned.Contains((c.ClassId, c.SubjectId)) || classIds.Contains(c.ClassId)).ToList();
        }
        var ids = rows.Select(c => c.Id).ToList();
        var lessonCounts = await courses.LessonCountsAsync(ids, ct);
        var studentCounts = await courses.ActiveEnrollmentCountsAsync(ids, ct);
        return rows.Select(c => LmsShapes.CourseListItem(c, lessonCounts.GetValueOrDefault(c.Id), studentCounts.GetValueOrDefault(c.Id))).ToList();
    }

    /// <summary>
    /// Tags arrive as a list of names and must come from the LMS tag master (spelling follows the master). Tags the course already
    /// carries are kept even if the master dropped them since, so an old course can still be saved. Stored as JSON text.
    /// </summary>
    private async Task<string?> CleanTagsAsync(IReadOnlyList<string?> list, List<string> current, CancellationToken ct)
    {
        var master = new Dictionary<string, string>();
        foreach (var t in await tags.ListOrderedByAsync(t => t.Id, ct)) master.TryAdd(t.Name.ToLowerInvariant(), t.Name);
        var keep = new Dictionary<string, string>();
        foreach (var t in current) keep.TryAdd(t.ToLowerInvariant(), t);
        var seen = new HashSet<string>();
        var result = new List<string>();
        foreach (var raw in list)
        {
            var text = raw ?? "null";
            var key = (text.StartsWith('#') ? text[1..] : text).Trim().ToLowerInvariant();
            if (key.Length == 0 || seen.Contains(key)) continue;
            var name = master.GetValueOrDefault(key) ?? keep.GetValueOrDefault(key)
                ?? throw HttpException.BadRequest($"\"{text.Trim()}\" is not in the tag master. Ask an admin to add it under LMS Tags.");
            seen.Add(key);
            result.Add(name);
        }
        if (result.Count > MaxTags) throw HttpException.BadRequest($"Use at most {MaxTags} tags");
        return result.Count > 0 ? JsonSerializer.Serialize(result, JsonDefaults.Options) : null;
    }

    /// <summary>The banner data URL, or null to clear it (not sent, null or '').</summary>
    private static string? CleanBanner(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        if (!BannerPattern().IsMatch(text)) throw HttpException.BadRequest("The banner must be a PNG, JPG or WebP image");
        if (text.Length > MaxBannerChars) throw HttpException.BadRequest("The banner image must be 200 KB or smaller");
        return text;
    }

    public async Task<int> CreateCourseAsync(LmsCourseRequestDto request, CancellationToken ct = default)
    {
        var classId = request.ClassId ?? 0;
        var subjectId = request.SubjectId ?? 0;
        var title = (request.Title ?? "").Trim();
        if (classId == 0 || subjectId == 0 || title.Length == 0) throw HttpException.BadRequest("Class, subject and course title are required");
        if (!await courses.ClassSubjectExistsAsync(classId, subjectId, ct)) throw HttpException.BadRequest("Choose a subject assigned to this class");
        var course = new LmsCourse
        {
            ClassId = classId,
            SubjectId = subjectId,
            Title = LmsRules.Cut(title, 160),
            Description = LmsRules.CutOrNull((request.Description ?? "").Trim(), 1000),
            Tags = await CleanTagsAsync(request.Tags ?? [], [], ct),
            BannerImage = CleanBanner(request.BannerImage),
            CertificateEnabled = request.CertificateEnabled == true,
            CreatedBy = user.Id,
            CreatedByName = user.Name,
        };
        if (user.Role == "teacher" && !await access.MayManageAsync(classId, subjectId, ct))
            throw HttpException.Forbidden("You can only create courses for your classes and subjects");
        if (await courses.TitleTakenAsync(classId, subjectId, course.Title, null, ct))
            throw HttpException.Conflict("A course with this title already exists for the class and subject");

        return await unitOfWork.InTransactionAsync(async () =>
        {
            courses.Add(course);
            await unitOfWork.SaveChangesAsync(ct);
            var students = await courses.ActiveStudentIdsOfClassAsync(classId, ct);
            if (students.Count > 0)
            {
                courses.AddEnrollments(students.Select(id => new LmsEnrollment { CourseId = course.Id, StudentId = id }));
                await unitOfWork.SaveChangesAsync(ct);
            }
            return course.Id;
        }, ct);
    }

    public async Task UpdateCourseAsync(int id, LmsCourseRequestDto request, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(id, ct);
        string? title = null;
        if (request.Title is not null)
        {
            title = request.Title.Trim();
            if (title.Length == 0) throw HttpException.BadRequest("Course title is required");
            title = LmsRules.Cut(title, 160);
            if (await courses.TitleTakenAsync(course.ClassId, course.SubjectId, title, course.Id, ct))
                throw HttpException.Conflict("A course with this title already exists for the class and subject");
        }
        // everything is checked before anything changes
        var newTags = request.Tags is not null ? await CleanTagsAsync(request.Tags, LmsShapes.ReadTags(course.Tags), ct) : null;
        var banner = request.BannerImage is not null ? CleanBanner(request.BannerImage) : null;

        if (title is not null) course.Title = title;
        if (request.Description is not null) course.Description = LmsRules.CutOrNull(request.Description.Trim(), 1000);
        if (request.Tags is not null) course.Tags = newTags;
        if (request.CertificateEnabled is { } certificate) course.CertificateEnabled = certificate;
        if (request.BannerImage is not null) course.BannerImage = banner;
        var wasPublished = course.Published;
        if (request.Published is { } published) course.Published = published;
        await unitOfWork.SaveChangesAsync(ct);
        if (!wasPublished && course.Published)
            await access.NotifyCourseStudentsAsync(course.Id, "LMS course published", course.Title, ct);
    }

    public async Task DeleteCourseAsync(int id, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(id, ct);
        var keys = await unitOfWork.InTransactionAsync(async () =>
        {
            // the deleted rows stop pointing at the files, which are removed once the delete is saved
            var found = new List<string?>();
            foreach (var l in await lessons.WithFilesOfCourseAsync(id, ct)) { found.Add(l.AttachmentKey); l.AttachmentKey = null; }
            foreach (var p in await lessons.PartsWithFilesAsync(null, id, ct)) { found.Add(p.AttachmentKey); p.AttachmentKey = null; }
            foreach (var m in await materials.WithFilesOfCourseAsync(id, ct)) { found.Add(m.AttachmentKey); m.AttachmentKey = null; }
            foreach (var s in await assignments.SubmissionsWithFilesAsync(null, id, ct)) { found.Add(s.AttachmentKey); s.AttachmentKey = null; }
            await unitOfWork.SaveChangesAsync(ct);
            unitOfWork.ClearTracking(); // the loaded lessons and files would block the delete; the soft-delete rules cascade to them
            courses.Remove(await courses.FindAsync(id, ct) ?? course);
            await unitOfWork.SaveChangesAsync(ct);
            return found;
        }, ct);
        foreach (var key in keys) await files.RemoveAsync(key, ct);
    }

    // ---------------------------------------------------------------- enrollments

    public async Task<List<LmsEnrollmentRowDto>> EnrollmentsAsync(int courseId, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var students = await courses.ActiveStudentsAsync(null, course.ClassId, ct);
        var active = (await courses.ActiveEnrollmentStudentIdsAsync(courseId, ct)).ToHashSet();
        return students.Select(s => new LmsEnrollmentRowDto(s.Id, s.AdmissionNo, $"{s.FirstName} {s.LastName}", active.Contains(s.Id))).ToList();
    }

    public async Task<LmsEnrollmentsSavedDto> SaveEnrollmentsAsync(int courseId, IReadOnlyList<double>? studentIds, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        if (studentIds is null || studentIds.Count > 1000 || studentIds.Any(n => !LmsRules.IsInteger(n) || n < 1))
            throw HttpException.BadRequest("Choose a valid student list");
        var ids = studentIds.Select(n => (int)n).Distinct().ToList();
        if (await courses.CountActiveStudentsInClassAsync(ids, course.ClassId, ct) != ids.Count)
            throw HttpException.BadRequest("Every enrolled student must be active and in this course’s class");
        await unitOfWork.InTransactionAsync(async () =>
        {
            var current = await courses.EnrollmentsAsync(courseId, ct);
            var have = current.Select(r => r.StudentId).ToHashSet();
            foreach (var row in current) row.Active = ids.Contains(row.StudentId);
            var missing = ids.Where(sid => !have.Contains(sid)).ToList();
            if (missing.Count > 0) courses.AddEnrollments(missing.Select(sid => new LmsEnrollment { CourseId = courseId, StudentId = sid }));
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
        return new LmsEnrollmentsSavedDto(true, ids.Count);
    }

    // ---------------------------------------------------------------- modules

    public async Task<List<JsonObject>> ListModulesAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        return (await modules.ListForCourseAsync(courseId, ct)).Select(m => JsonDefaults.ToJsonObject(m)).ToList();
    }

    public async Task<int> SaveModuleAsync(int courseId, LmsModuleRequestDto request, int? moduleId = null, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 160) throw HttpException.BadRequest("Module title is required and must be 160 characters or fewer");
        var sequence = request.Sequence ?? 1;
        if (!LmsRules.IsInteger(sequence) || sequence < 1 || sequence > 10000) throw HttpException.BadRequest("Module order must be from 1 to 10000");
        var description = LmsRules.CutOrNull((request.Description ?? "").Trim(), 1000);
        var published = request.Published == true;

        LmsModule row;
        var wasPublished = false;
        if (moduleId is { } mid)
        {
            row = await modules.FindInCourseAsync(mid, courseId, ct) ?? throw HttpException.NotFound("Module not found");
            wasPublished = row.Published;
        }
        else
        {
            row = new LmsModule { CourseId = courseId };
            modules.Add(row);
        }
        row.Title = title;
        row.Description = description;
        row.Sequence = (int)sequence;
        row.Published = published;
        await unitOfWork.SaveChangesAsync(ct);
        if (!wasPublished && row.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS module", row.Title, ct);
        return row.Id;
    }

    public async Task DeleteModuleAsync(int courseId, int moduleId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var row = await modules.FindInCourseAsync(moduleId, courseId, ct) ?? throw HttpException.NotFound("Module not found");
        if (await lessons.CountByModuleAsync(moduleId, ct) > 0) throw HttpException.Conflict("Move or delete this module’s lessons before deleting it");
        modules.Remove(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- announcements

    public async Task<List<JsonObject>> ListAnnouncementsAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        return (await courses.AnnouncementsAsync(courseId, false, ct)).Select(a => JsonDefaults.ToJsonObject(a)).ToList();
    }

    public async Task<int> CreateAnnouncementAsync(int courseId, LmsAnnouncementRequestDto request, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var title = (request.Title ?? "").Trim();
        var body = (request.Body ?? "").Trim();
        if (title.Length == 0 || body.Length == 0) throw HttpException.BadRequest("Announcement title and message are required");
        var row = new LmsAnnouncement
        {
            CourseId = courseId, Title = LmsRules.Cut(title, 160), Body = LmsRules.Cut(body, 12000), Published = request.Published != false,
            CreatedByName = user.Name,
        };
        courses.AddAnnouncement(row);
        await unitOfWork.SaveChangesAsync(ct);
        if (row.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, $"Course announcement: {row.Title}", LmsRules.Cut(body, 240), ct);
        return row.Id;
    }

    public async Task DeleteAnnouncementAsync(int courseId, int announcementId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var row = await courses.FindAnnouncementAsync(announcementId, courseId, ct) ?? throw HttpException.NotFound("Announcement not found");
        courses.RemoveAnnouncement(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- gradebook

    public async Task<LmsGradebookDto> GradebookAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct, "You cannot view this course gradebook");
        var enrolledIds = await courses.ActiveEnrollmentStudentIdsAsync(courseId, ct);
        var students = await courses.ActiveStudentsAsync(enrolledIds, null, ct);
        var assignmentRows = (await assignments.ListForCourseAsync(courseId, false, ct)).OrderBy(a => a.Id).ToList();
        var quizRows = await quizzes.ListForCourseAsync(courseId, false, ct);
        var lessonIds = await lessons.PublishedIdsAsync(courseId, ct);
        var studentIds = students.Select(s => s.Id).ToList();
        var submissions = await assignments.SubmissionsAsync(studentIds, assignmentRows.Select(a => a.Id).ToList(), ct);
        var attempts = await quizzes.AttemptsAsync(studentIds, quizRows.Select(q => q.Id).ToList(), ct);
        var progress = await lessons.ProgressAsync(studentIds, lessonIds, ct);
        var maxScores = quizRows.ToDictionary(q => q.Id, q => LmsRules.QuizMaxScore(q.Questions));

        return new LmsGradebookDto(
            assignmentRows.Select(a => new LmsGradebookAssignmentDto(a.Id, a.Title, a.MaxScore)).ToList(),
            quizRows.Select(q => new LmsGradebookQuizDto(q.Id, q.Title, maxScores[q.Id])).ToList(),
            students.Select(s =>
            {
                var mine = progress.Where(p => p.StudentId == s.Id).ToList();
                var completed = mine.Count(p => p.CompletedAt is not null);
                return new LmsGradebookRowDto(
                    s.Id, s.AdmissionNo, $"{s.FirstName} {s.LastName}",
                    mine.Count(p => p.ViewedAt is not null || p.CompletedAt is not null),
                    mine.Sum(p => p.ViewCount != 0 ? p.ViewCount : p.CompletedAt is not null ? 1 : 0),
                    completed, lessonIds.Count,
                    lessonIds.Count == 0 || !mine.Any(p => p.CompletedAt is not null || p.ViewedAt is not null) ? "Not started"
                        : completed >= lessonIds.Count ? "Completed" : "In progress",
                    assignmentRows.Select(a =>
                    {
                        var sub = submissions.FirstOrDefault(x => x.StudentId == s.Id && x.AssignmentId == a.Id);
                        return new LmsGradebookCellDto(sub is not null, LmsRules.DecimalText(sub?.Score), sub?.Feedback);
                    }).ToList(),
                    quizRows.Select(q =>
                    {
                        var tries = attempts.Where(x => x.StudentId == s.Id && x.QuizId == q.Id).ToList();
                        return new LmsGradebookQuizCellDto(tries.Count, tries.Count > 0 ? tries.Max(x => (double)x.Score) : null, maxScores[q.Id]);
                    }).ToList());
            }).ToList());
    }
}
