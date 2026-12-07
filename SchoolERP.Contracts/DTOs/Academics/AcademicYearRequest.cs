using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

/// <summary>Fields accepted when creating or updating an academic year.</summary>
public sealed record AcademicYearRequest
{
    public string? Name { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}
