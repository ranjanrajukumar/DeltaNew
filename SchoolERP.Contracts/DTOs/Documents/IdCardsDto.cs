namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>ID cards with the school name and current academic year.</summary>
public sealed record IdCardsDto<T>(string School, string? AcademicYear, List<T> Cards);
