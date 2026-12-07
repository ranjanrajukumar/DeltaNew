using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Library;

/// <summary>
/// POST /api/library/issues. Days is text on purpose: the service treats "" as "use the default loan period" but a null as
/// an invalid period, and a numeric type would turn "" into null.
/// </summary>
public sealed record LibraryIssueRequestDto(int? BookId, int? StudentId, string? Days);
