using System.Linq.Expressions;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>
/// Reads and writes behind the settings area: the school logo (a photos row for entity 'school', id 0), the school profile's
/// academic years, and the counts and rows the implementation checklist (setup) is ticked from.
/// </summary>
public interface ISettingsAdminRepository
{
    /// <summary>The school logo with its bytes, read-only; null when none was uploaded.</summary>
    Task<Photo?> SchoolLogoAsync(CancellationToken ct = default);

    /// <summary>The logo's name, size and last change, without its bytes; null when none was uploaded.</summary>
    Task<(string? Name, int Size, DateTime UpdatedAt)?> SchoolLogoInfoAsync(CancellationToken ct = default);

    /// <summary>Deletes every school logo row (they are hard-deleted); returns how many there were.</summary>
    Task<int> RemoveSchoolLogosAsync(CancellationToken ct = default);

    void AddPhoto(Photo photo);

    /// <summary>Every academic year, newest start first.</summary>
    Task<List<AcademicYear>> AcademicYearsNewestFirstAsync(CancellationToken ct = default);

    /// <summary>When a school.* setting last changed; null when none has been saved.</summary>
    Task<DateTime?> LastSchoolSettingChangeAsync(CancellationToken ct = default);

    /// <summary>How many rows of a table there are (deleted rows not counted), optionally only those matching a condition.</summary>
    Task<int> CountAsync<T>(Expression<Func<T, bool>>? where = null, CancellationToken ct = default) where T : class;

    /// <summary>Every class by name and section.</summary>
    Task<List<SchoolClass>> ClassesByNameAsync(CancellationToken ct = default);

    Task<List<int?>> ActiveStudentClassIdsAsync(CancellationToken ct = default);

    Task<List<(int ClassId, int? StaffId)>> ClassSubjectTeachersAsync(CancellationToken ct = default);

    Task<List<int>> TimetableClassIdsAsync(CancellationToken ct = default);

    Task<List<int>> FeeStructureClassIdsAsync(CancellationToken ct = default);

    Task<List<int>> ExamClassIdsAsync(CancellationToken ct = default);

    /// <summary>"First Last" of every staff member by id.</summary>
    Task<Dictionary<int, string>> StaffNamesAsync(CancellationToken ct = default);

    /// <summary>The login with this email, read-only; null when there is none.</summary>
    Task<User?> UserByEmailAsync(string email, CancellationToken ct = default);
}
