using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Course modules (lms_modules): the units lessons are grouped into.</summary>
public interface ILmsModuleRepository : IRepository<LmsModule>
{
    /// <summary>The course's modules in order (read-only).</summary>
    Task<List<LmsModule>> ListForCourseAsync(int courseId, CancellationToken ct = default);

    Task<LmsModule?> FindInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<bool> ExistsInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<bool> PublishedInCourseAsync(int id, int courseId, CancellationToken ct = default);

    Task<List<int>> PublishedIdsAsync(int courseId, CancellationToken ct = default);
}
