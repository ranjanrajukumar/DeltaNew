using SchoolERP.Contracts.DTOs.Academics;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Which subjects each class studies.</summary>
public interface IClassSubjectService
{
    Task<List<object>> ListAsync(CancellationToken ct = default);

    Task<int> CreateAsync(ClassSubjectRequestDto request, CancellationToken ct = default);

    Task UpdateAsync(int id, ClassSubjectRequestDto request, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Gives each class (all when none are listed) its board's default subjects and periods per week.</summary>
    Task<object> ApplyTemplateAsync(IReadOnlyList<int>? classIds, CancellationToken ct = default);
}
