using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A room row plus its hostel name and beds in use.</summary>
public sealed record HostelRoomResponseDto(int Id, int HostelId, string RoomNo, int Capacity, decimal MonthlyFee, string HostelName, int Occupied)
    : AuditedRowDto;
