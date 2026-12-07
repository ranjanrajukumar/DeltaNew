using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Domain.Entities;

using SchoolERP.Contracts.DTOs.Academics;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Links to study material per class and subject.</summary>
public interface IStudyMaterialService
{
    Task<List<JsonObject>> ListAsync(int? classId, int? subjectId, CancellationToken ct = default);

    Task<int> CreateAsync(StudyMaterialRequestDto request, CancellationToken ct = default);

    Task UpdateAsync(int id, StudyMaterialRequestDto request, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
