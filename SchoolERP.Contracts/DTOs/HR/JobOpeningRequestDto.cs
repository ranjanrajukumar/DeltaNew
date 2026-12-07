using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>
/// A job opening (create or update). Vacancies stays text so a blank ('') still means the default of 1, as in Node,
/// while a number (or numeric text) is read as the count.
/// </summary>
public sealed record JobOpeningRequestDto(
    string? Title,
    int? DepartmentId,
    string? Vacancies,
    string? Description,
    DateOnly? ClosingDate,
    string? Status);
