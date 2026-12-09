using System.Text.Json.Nodes;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>The implementation checklist and class readiness (the Node app's settings/setup.service.js).</summary>
public interface ISetupService
{
    /// <summary>How ready each class is: its class teacher, subjects, timetable and fee structure, with the issues left.</summary>
    Task<List<JsonObject>> ClassReadinessAsync(CancellationToken ct = default);

    /// <summary>{ steps, phases, progress, classes }: each step ticked from the school's real data.</summary>
    Task<JsonObject> StatusAsync(CancellationToken ct = default);
}
