using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Boards;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// /api/boards and /api/board-registration (the Node app's boards.routes.js and boardRegistration.routes.js): boards with their
/// affiliation standing, per-board figures, affiliation records, and each student's registration with the class's board.
/// Rule versions themselves go through <see cref="IBoardService"/>.
/// </summary>
public interface IBoardAdminService
{
    /// <summary>Each board, whether the software runs it, its classes and the school's affiliation standing.</summary>
    Task<List<JsonObject>> ListAsync(CancellationToken ct = default);

    /// <summary>Classes, active students, exams, timetable periods and registrations per board.</summary>
    Task<List<JsonObject>> AnalyticsAsync(CancellationToken ct = default);

    /// <summary>Switches a board on or off (a board with classes cannot be switched off).</summary>
    Task SetEnabledAsync(int id, BoardToggleRequestDto request, CancellationToken ct = default);

    Task<int> CreateAffiliationAsync(BoardAffiliationRequestDto request, CancellationToken ct = default);

    Task UpdateAffiliationAsync(int id, BoardAffiliationRequestDto request, CancellationToken ct = default);

    /// <summary>The class's board and each active student with their registration for it.</summary>
    Task<JsonObject> RegistrationsAsync(string? classId, CancellationToken ct = default);

    /// <summary>Saves a student's registration with the board of their class.</summary>
    Task SaveRegistrationAsync(int studentId, BoardRegistrationRequestDto request, CancellationToken ct = default);
}
