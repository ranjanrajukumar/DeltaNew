using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Timetable;

/// <summary>{ roomId, date, period, purpose }: book a room for one period of a day.</summary>
public sealed record RoomBookingRequestDto(int? RoomId, DateOnly? Date, int? Period, string? Purpose);
