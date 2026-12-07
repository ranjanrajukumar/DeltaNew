using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Course materials (lms_materials): the Content Library of files and links.</summary>
public interface ILmsMaterialRepository : IRepository<LmsMaterial>
{
    /// <summary>The course's materials, newest first (read-only).</summary>
    Task<List<LmsMaterial>> ListForCourseAsync(int courseId, bool publishedOnly, CancellationToken ct = default);

    Task<LmsMaterial?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<LmsMaterial?> GetInCourseAsync(int id, int courseId, CancellationToken ct = default);

    /// <summary>A published file material of a published course of this class (read-only).</summary>
    Task<LmsMaterial?> LearnerFileAsync(int id, int? classId, CancellationToken ct = default);

    /// <summary>The course's materials that hold a stored file, tracked.</summary>
    Task<List<LmsMaterial>> WithFilesOfCourseAsync(int courseId, CancellationToken ct = default);
}
