using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>{ slotId, date, substituteId, reason? }: a teacher covering a timetable period on a date.</summary>
public sealed record SubstitutionRequestDto(int? SlotId, DateOnly? Date, int? SubstituteId, string? Reason);
