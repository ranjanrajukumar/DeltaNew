using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Domain.Entities;

using SchoolERP.Contracts.DTOs.Academics;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Syllabus topics and how far each class has got.</summary>
public interface ISyllabusService
{
    Task<List<SyllabusTopic>> ListAsync(int? classId, int? subjectId, CancellationToken ct = default);

    Task<List<object>> ProgressAsync(CancellationToken ct = default);

    Task<int> CreateAsync(SyllabusTopicRequestDto request, CancellationToken ct = default);

    Task UpdateAsync(int id, SyllabusTopicRequestDto request, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
