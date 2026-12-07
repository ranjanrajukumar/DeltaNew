using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A hostel row plus its room count, beds (capacity) and beds in use (occupied).</summary>
public sealed record HostelResponseDto(
    int Id, string Name, string Type, string? WardenName, string? WardenPhone, string? Address, int RoomCount, int Capacity, int Occupied) : AuditedRowDto;
