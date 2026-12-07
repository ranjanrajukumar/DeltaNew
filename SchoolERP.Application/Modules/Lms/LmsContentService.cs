using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <inheritdoc cref="ILmsContentService"/>
public sealed class LmsContentService(
    LmsAccess access, ILmsLessonRepository lessons, ILmsModuleRepository modules, ILmsMaterialRepository materials, LmsFileStore files,
    IUnitOfWork unitOfWork) : ILmsContentService
{
    private static readonly string[] PartKinds = ["text", "video", "link", "file"];
    private static readonly string[] MaterialKinds = ["file", "link", "video"];

    private static FilesService.Download Download(string? mime, string? name, byte[] bytes) =>
        new(mime ?? "application/octet-stream", name ?? "file", bytes);

    /// <summary>Stores the new file, points the row at it, then removes the file it replaces (or the new one if saving failed).</summary>
    private async Task ReplaceFileAsync(byte[] bytes, string? oldKey, Action<string> apply, CancellationToken ct)
    {
        var key = await files.PutAsync(bytes, ct);
        try
        {
            apply(key);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch
        {
            await files.RemoveAsync(key, ct);
            throw;
        }
        if (oldKey is not null) await files.RemoveAsync(oldKey, ct);
    }

    // ---------------------------------------------------------------- lessons

    public async Task<List<LmsLessonDto>> ListLessonsAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        return LmsShapes.InReadingOrder(await lessons.ListForCourseAsync(courseId, ct)).Select(LmsShapes.Lesson).ToList();
    }

    public async Task<int> SaveLessonAsync(int courseId, LmsLessonRequestDto request, int? lessonId = null, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0) throw HttpException.BadRequest("Lesson title is required");
        int? moduleId = null;
        if (request.ModuleId is { } m)
        {
            if (!LmsRules.IsInteger(m) || m > int.MaxValue || m < int.MinValue || !await modules.ExistsInCourseAsync((int)m, courseId, ct))
                throw HttpException.BadRequest("Choose a module from this course");
            moduleId = (int)m;
        }
        var videoUrl = LmsRules.SafeUrl(request.VideoUrl, "Video link");
        var resourceUrl = LmsRules.SafeUrl(request.ResourceUrl, "Resource link");
        // Math.max(1, parseInt(sequence) || 1)
        var parsed = request.Sequence is { } s && double.IsFinite(s) && Math.Abs(s) < int.MaxValue ? (int)Math.Truncate(s) : 0;
        var sequence = Math.Max(1, parsed == 0 ? 1 : parsed);

        LmsLesson lesson;
        var wasPublished = false;
        if (lessonId is { } lid)
        {
            lesson = await lessons.FindInCourseAsync(lid, courseId, ct) ?? throw HttpException.NotFound("Lesson not found");
            wasPublished = lesson.Published;
        }
        else
        {
            lesson = new LmsLesson { CourseId = courseId };
            lessons.Add(lesson);
        }
        lesson.ModuleId = moduleId;
        lesson.Title = LmsRules.Cut(title, 160);
        lesson.Content = LmsRules.CutOrNull(request.Content, 12000);
        lesson.VideoUrl = videoUrl;
        lesson.ResourceUrl = resourceUrl;
        lesson.Sequence = sequence;
        lesson.Published = request.Published == true;
        await unitOfWork.SaveChangesAsync(ct);
        if (!wasPublished && lesson.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS lesson", lesson.Title, ct);
        return lesson.Id;
    }

    public async Task DeleteLessonAsync(int courseId, int lessonId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var lesson = await lessons.FindInCourseAsync(lessonId, courseId, ct) ?? throw HttpException.NotFound("Lesson not found");
        var keys = await unitOfWork.InTransactionAsync(async () =>
        {
            var found = new List<string?> { lesson.AttachmentKey };
            lesson.AttachmentKey = null;
            foreach (var p in await lessons.PartsWithFilesAsync(lessonId, null, ct)) { found.Add(p.AttachmentKey); p.AttachmentKey = null; }
            await unitOfWork.SaveChangesAsync(ct);
            unitOfWork.ClearTracking(); // the loaded parts would block the delete; the soft-delete rules cascade to them
            lessons.Remove(await lessons.FindInCourseAsync(lessonId, courseId, ct) ?? lesson);
            await unitOfWork.SaveChangesAsync(ct);
            return found;
        }, ct);
        foreach (var key in keys) await files.RemoveAsync(key, ct);
    }

    public async Task<LmsUploadResultDto> UploadLessonFileAsync(int courseId, int lessonId, byte[] bytes, string? name, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var lesson = await lessons.FindInCourseAsync(lessonId, courseId, ct) ?? throw HttpException.NotFound("Lesson not found");
        var (fileName, mime) = LmsRules.CheckLessonFile(bytes, name);
        await ReplaceFileAsync(bytes, lesson.AttachmentKey, key =>
        {
            lesson.AttachmentData = null;
            lesson.AttachmentKey = key;
            lesson.AttachmentName = fileName;
            lesson.AttachmentMime = mime;
            lesson.AttachmentSize = bytes.Length;
        }, ct);
        if (lesson.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS learning resource", lesson.Title, ct);
        return new LmsUploadResultDto(true, fileName, bytes.Length);
    }

    public async Task<FilesService.Download> ReadLessonFileAsync(int courseId, int lessonId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct, "You cannot view this course");
        var row = await lessons.GetInCourseAsync(lessonId, courseId, ct);
        var bytes = row is null ? null : await access.ReadAttachmentAsync(row.AttachmentKey, row.AttachmentData, ct);
        if (bytes is null) throw HttpException.NotFound("Lesson document not found");
        return Download(row!.AttachmentMime, row.AttachmentName, bytes);
    }

    // ---------------------------------------------------------------- lesson parts

    private async Task<(LmsCourse Course, LmsLesson Lesson)> PartContextAsync(int courseId, int lessonId, CancellationToken ct)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var lesson = await lessons.GetHeaderAsync(lessonId, courseId, ct) ?? throw HttpException.NotFound("Lesson not found");
        return (course, lesson);
    }

    public async Task<List<LmsPartDto>> ListPartsAsync(int courseId, int lessonId, CancellationToken ct = default)
    {
        await PartContextAsync(courseId, lessonId, ct);
        return (await lessons.PartsAsync(lessonId, ct)).Select(LmsShapes.Part).ToList();
    }

    public async Task<int> SavePartAsync(int courseId, int lessonId, LmsPartRequestDto request, int? partId = null, CancellationToken ct = default)
    {
        var (course, lesson) = await PartContextAsync(courseId, lessonId, ct);
        LmsLessonPart? existing = null;
        if (partId is { } pid) existing = await lessons.FindPartAsync(pid, lessonId, ct) ?? throw HttpException.NotFound("Lesson part not found");
        var kind = existing?.Kind ?? request.Kind;
        if (kind is null || !PartKinds.Contains(kind)) throw HttpException.BadRequest("Choose a part type: text, video link, web link or file");
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 160) throw HttpException.BadRequest("Part title is required and must be 160 characters or fewer");
        var sequence = request.Sequence ?? 1;
        if (!LmsRules.IsInteger(sequence) || sequence < 1 || sequence > 10000) throw HttpException.BadRequest("Part order must be from 1 to 10000");
        var content = LmsRules.CutOrNull(request.Content, 12000);
        var linked = kind is "video" or "link";
        var url = linked ? LmsRules.SafeUrl(request.Url, kind == "video" ? "Video link" : "Web link") : null;
        if (kind == "text" && content is null) throw HttpException.BadRequest("Write the text for this part");
        if (linked && url is null) throw HttpException.BadRequest($"Enter the {(kind == "video" ? "video" : "web")} link");

        var part = existing ?? new LmsLessonPart { CourseId = courseId, LessonId = lessonId, Kind = kind };
        var wasPublished = existing?.Published == true;
        part.Title = title;
        part.Sequence = (int)sequence;
        part.Content = content;
        part.Url = url;
        part.Published = request.Published == true;
        if (existing is null) lessons.AddPart(part);
        await unitOfWork.SaveChangesAsync(ct);
        if (wasPublished) return part.Id;
        if (part.Published && lesson.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS lesson material", $"{lesson.Title}: {part.Title}", ct);
        return part.Id;
    }

    public async Task DeletePartAsync(int courseId, int lessonId, int partId, CancellationToken ct = default)
    {
        await PartContextAsync(courseId, lessonId, ct);
        var part = await lessons.FindPartAsync(partId, lessonId, ct) ?? throw HttpException.NotFound("Lesson part not found");
        var key = part.AttachmentKey;
        await unitOfWork.InTransactionAsync(async () =>
        {
            if (key is not null)
            {
                part.AttachmentKey = null;
                await unitOfWork.SaveChangesAsync(ct);
            }
            lessons.RemovePart(part);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
        await files.RemoveAsync(key, ct);
    }

    public async Task<LmsUploadResultDto> UploadPartFileAsync(int courseId, int lessonId, int partId, byte[] bytes, string? name, CancellationToken ct = default)
    {
        var (course, lesson) = await PartContextAsync(courseId, lessonId, ct);
        var part = await lessons.FindPartAsync(partId, lessonId, ct) ?? throw HttpException.NotFound("Lesson part not found");
        if (part.Kind != "file") throw HttpException.BadRequest("Only a file part can hold an uploaded file");
        var (fileName, mime) = LmsRules.CheckLessonFile(bytes, name);
        await ReplaceFileAsync(bytes, part.AttachmentKey, key =>
        {
            part.AttachmentKey = key;
            part.AttachmentName = fileName;
            part.AttachmentMime = mime;
            part.AttachmentSize = bytes.Length;
        }, ct);
        if (part.Published && lesson.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS learning resource", $"{lesson.Title}: {part.Title}", ct);
        return new LmsUploadResultDto(true, fileName, bytes.Length);
    }

    public async Task<FilesService.Download> ReadPartFileAsync(int courseId, int lessonId, int partId, CancellationToken ct = default)
    {
        await PartContextAsync(courseId, lessonId, ct);
        var row = await lessons.GetPartAsync(partId, lessonId, ct);
        var bytes = !string.IsNullOrEmpty(row?.AttachmentKey) ? await files.GetAsync(row.AttachmentKey, ct) : null;
        if (bytes is null) throw HttpException.NotFound("Lesson file not found");
        return Download(row!.AttachmentMime, row.AttachmentName, bytes);
    }

    // ---------------------------------------------------------------- course materials (Content Library)

    public async Task<List<LmsMaterialDto>> ListMaterialsAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        return (await materials.ListForCourseAsync(courseId, false, ct)).Select(LmsShapes.Material).ToList();
    }

    public async Task<int> SaveMaterialAsync(int courseId, LmsMaterialRequestDto request, int? materialId = null, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        LmsMaterial? existing = null;
        if (materialId is { } mid) existing = await materials.FindInCourseAsync(mid, courseId, ct) ?? throw HttpException.NotFound("Material not found");
        var kind = existing?.Kind ?? request.Kind;
        if (kind is null || !MaterialKinds.Contains(kind)) throw HttpException.BadRequest("Choose a material type: file, web link or video link");
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 160) throw HttpException.BadRequest("Material title is required and must be 160 characters or fewer");
        var url = kind == "file" ? null : LmsRules.SafeUrl(request.Url, kind == "video" ? "Video link" : "Web link");
        if (kind != "file" && url is null) throw HttpException.BadRequest($"Enter the {(kind == "video" ? "video" : "web")} link");

        var row = existing ?? new LmsMaterial { CourseId = courseId, Kind = kind };
        var wasPublished = existing?.Published == true;
        row.Title = title;
        row.Description = LmsRules.CutOrNull((request.Description ?? "").Trim(), 1000);
        row.Url = url;
        row.Published = request.Published == true;
        if (existing is null) materials.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        if (wasPublished) return row.Id;
        if (row.Published && course.Published && row.Kind != "file")
            await access.NotifyCourseStudentsAsync(courseId, "New LMS learning material", row.Title, ct);
        return row.Id;
    }

    public async Task DeleteMaterialAsync(int courseId, int materialId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var row = await materials.FindInCourseAsync(materialId, courseId, ct) ?? throw HttpException.NotFound("Material not found");
        var key = row.AttachmentKey;
        await unitOfWork.InTransactionAsync(async () =>
        {
            if (key is not null)
            {
                row.AttachmentKey = null;
                await unitOfWork.SaveChangesAsync(ct);
            }
            materials.Remove(row);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
        await files.RemoveAsync(key, ct);
    }

    public async Task<LmsUploadResultDto> UploadMaterialFileAsync(int courseId, int materialId, byte[] bytes, string? name, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var row = await materials.FindInCourseAsync(materialId, courseId, ct) ?? throw HttpException.NotFound("Material not found");
        if (row.Kind != "file") throw HttpException.BadRequest("Only a file material can hold an uploaded file");
        var (fileName, mime) = LmsRules.CheckLessonFile(bytes, name);
        await ReplaceFileAsync(bytes, row.AttachmentKey, key =>
        {
            row.AttachmentKey = key;
            row.AttachmentName = fileName;
            row.AttachmentMime = mime;
            row.AttachmentSize = bytes.Length;
        }, ct);
        if (row.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS learning material", row.Title, ct);
        return new LmsUploadResultDto(true, fileName, bytes.Length);
    }

    public async Task<FilesService.Download> ReadMaterialFileAsync(int courseId, int materialId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var row = await materials.GetInCourseAsync(materialId, courseId, ct);
        var bytes = !string.IsNullOrEmpty(row?.AttachmentKey) ? await files.GetAsync(row.AttachmentKey, ct) : null;
        if (bytes is null) throw HttpException.NotFound("Material file not found");
        return Download(row!.AttachmentMime, row.AttachmentName, bytes);
    }
}
