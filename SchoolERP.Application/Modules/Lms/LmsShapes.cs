using System.Text.Json;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <summary>The response shapes of lms.service.js (shapeCourse, shapeLesson, shapePart, shapeMaterial).</summary>
public static class LmsShapes
{
    /// <summary>The course's tags (stored as JSON text); [] when missing or unreadable.</summary>
    public static List<string> ReadTags(string? tags)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(tags ?? "[]", JsonDefaults.Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string? ClassName(LmsCourse c) => c.SchoolClass is null ? null : $"{c.SchoolClass.Name}-{c.SchoolClass.Section}";

    public static LmsCourseListItemDto CourseListItem(LmsCourse c, int lessonCount, int studentCount) => new(
        c.Id, c.ClassId, c.SubjectId, c.Title, c.Description, ReadTags(c.Tags), c.CertificateEnabled, c.BannerImage, c.Published,
        ClassName(c), c.Subject?.Name, c.CreatedByName, lessonCount, studentCount);

    private static bool HasLessonFile(LmsLesson l) => !string.IsNullOrEmpty(l.AttachmentData) || !string.IsNullOrEmpty(l.AttachmentName);

    public static LmsLessonDto Lesson(LmsLesson l) => new(
        l.Id, l.CourseId, l.ModuleId, l.LmsModule?.Title, l.LmsModule?.Sequence, l.Title, l.Content, l.VideoUrl, l.ResourceUrl, l.Sequence,
        l.Published, l.AttachmentName, l.AttachmentMime, l.AttachmentSize, HasLessonFile(l));

    public static LmsStudentLessonDto StudentLesson(LmsLesson l, List<LmsPartDto> parts, LmsProgress? p) => new(
        l.Id, l.CourseId, l.ModuleId, l.LmsModule?.Title, l.LmsModule?.Sequence, l.Title, l.Content, l.VideoUrl, l.ResourceUrl, l.Sequence,
        l.Published, l.AttachmentName, l.AttachmentMime, l.AttachmentSize, HasLessonFile(l), parts,
        p?.CompletedAt, p?.ViewedAt ?? p?.CompletedAt, p is null ? 0 : p.ViewCount != 0 ? p.ViewCount : p.CompletedAt is not null ? 1 : 0);

    public static LmsPartDto Part(LmsLessonPart p) => new(
        p.Id, p.LessonId, p.Kind, p.Title, p.Content, p.Url, p.Sequence, p.Published, p.AttachmentName, p.AttachmentMime, p.AttachmentSize,
        !string.IsNullOrEmpty(p.AttachmentKey));

    public static LmsMaterialDto Material(LmsMaterial m) => new(
        m.Id, m.CourseId, m.Kind, m.Title, m.Description, m.Url, m.Published, m.AttachmentName, m.AttachmentMime, m.AttachmentSize,
        !string.IsNullOrEmpty(m.AttachmentKey), m.CreatedAt);

    /// <summary>The lessons in reading order: module order (lessons outside a module first), then lesson order, then id.</summary>
    public static List<LmsLesson> InReadingOrder(IEnumerable<LmsLesson> lessons) =>
        lessons.OrderBy(l => l.LmsModule?.Sequence ?? 0).ThenBy(l => l.Sequence).ThenBy(l => l.Id).ToList();
}
