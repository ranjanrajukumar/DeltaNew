using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

public sealed record CalendarEventRequestDto(string? Title, string? Type, DateOnly? StartDate, DateOnly? EndDate, string? Audience, string? Description);
