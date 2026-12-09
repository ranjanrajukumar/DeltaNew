using SchoolERP.Contracts.DTOs.Safety;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Health and safety (the Node app's safety.service.js): clinic visits, incidents and the health report.</summary>
public interface ISafetyService
{
    Task<List<ClinicVisitResponseDto>> VisitsAsync(CancellationToken ct = default);
    Task<List<IncidentResponseDto>> IncidentsAsync(CancellationToken ct = default);
    Task<HealthSummaryDto> SummaryAsync(CancellationToken ct = default);
}
