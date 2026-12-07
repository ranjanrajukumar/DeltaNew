namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A room in a hostel (create or partial update).</summary>
public sealed record HostelRoomRequestDto(int? HostelId, string? RoomNo, int? Capacity, decimal? MonthlyFee);
