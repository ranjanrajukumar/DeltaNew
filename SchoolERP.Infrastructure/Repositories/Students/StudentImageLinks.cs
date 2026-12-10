using Microsoft.EntityFrameworkCore;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

/// <summary>
/// One person can be an enquiry/application (admissions row) and a registration/student at once: admissions.student_id links
/// them (set by "Transfer to registration" and "Transfer to admission"). A picture uploaded on either record is shown on both:
/// the record's own picture first, else the linked record's.
/// </summary>
internal static class StudentImageLinks
{
    private const string Student = StudentImages.StudentForm;
    private const string Admission = StudentImages.AdmissionForm;

    /// <summary>The pictures of this category on the record and on the record linked to it.</summary>
    public static IQueryable<StudentImage> Linked(ApplicationDbContext db, string form, int id, string category)
    {
        var images = db.Set<StudentImage>().Where(i => i.Category == category);
        var admissions = db.Set<Admission>();
        return form == Student
            ? images.Where(i => (i.FormName == Student && i.StudentId == id)
                || (i.FormName == Admission && admissions.Any(a => a.Id == i.StudentId && a.StudentId == id)))
            : images.Where(i => (i.FormName == Admission && i.StudentId == id)
                || (i.FormName == Student && admissions.Any(a => a.Id == id && a.StudentId == i.StudentId)));
    }

    /// <summary>The picture to show: the record's own (newest), else the linked record's.</summary>
    public static Task<StudentImage?> PictureAsync(ApplicationDbContext db, string form, int id, string category, CancellationToken ct) =>
        Linked(db, form, id, category).AsNoTracking()
            .OrderByDescending(i => i.FormName == form).ThenByDescending(i => i.IdCode).FirstOrDefaultAsync(ct);

    /// <summary>Which of these records have a picture of this category, their own or their linked record's.</summary>
    public static async Task<HashSet<int>> OwnersAsync(ApplicationDbContext db, string form, string category, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var images = db.Set<StudentImage>().Where(i => i.Category == category);
        var own = await images.Where(i => i.FormName == form && ids.Contains(i.StudentId)).Select(i => i.StudentId).Distinct().ToListAsync(ct);
        var linked = form == Student
            ? await db.Set<Admission>()
                .Where(a => a.StudentId != null && ids.Contains(a.StudentId.Value)
                    && images.Any(i => i.FormName == Admission && i.StudentId == a.Id))
                .Select(a => a.StudentId!.Value).Distinct().ToListAsync(ct)
            : await db.Set<Admission>()
                .Where(a => ids.Contains(a.Id) && a.StudentId != null
                    && images.Any(i => i.FormName == Student && i.StudentId == a.StudentId))
                .Select(a => a.Id).Distinct().ToListAsync(ct);
        return [.. own, .. linked];
    }
}
