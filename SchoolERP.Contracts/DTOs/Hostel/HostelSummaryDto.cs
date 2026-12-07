namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>Occupancy per hostel, the monthly rent roll (text with two decimals, as Node's toFixed(2)), and today's roll call and visitors.</summary>
public sealed record HostelSummaryDto(
    int Boarders,
    List<HostelResponseDto> Hostels,
    int FullRooms,
    int EmptyRooms,
    string MonthlyIncome,
    int VisitorsInside,
    HostelRollCallCountsDto Today);

/// <summary>How many boarders were marked present, absent and on leave.</summary>
public sealed record HostelRollCallCountsDto(int Present, int Absent, int Leave);
