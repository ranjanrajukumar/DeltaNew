using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Hostel;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Boarding: hostels and rooms, allocation, fees, night roll call, mess menu, visitors (the Node app's hostel.service.js).</summary>
public interface IHostelService
{
    /// <summary>Hostels with roomCount, capacity (beds) and occupied (beds in use).</summary>
    Task<List<HostelResponseDto>> HostelsAsync(CancellationToken ct = default);
    /// <summary>A hostel that still has rooms cannot be deleted.</summary>
    Task DeleteHostelAsync(int id, CancellationToken ct = default);
    /// <summary>Rooms with hostelName and occupied.</summary>
    Task<List<HostelRoomResponseDto>> RoomsAsync(CancellationToken ct = default);
    /// <summary>A room with students in it cannot be deleted.</summary>
    Task DeleteRoomAsync(int id, CancellationToken ct = default);

    Task<List<HostelAllocationResponseDto>> AllocationsAsync(int? hostelId, CancellationToken ct = default);
    /// <summary>Puts a student in a room (or moves them), within the room's beds and the hostel's gender.</summary>
    Task AllocateStudentAsync(HostelAllocationRequestDto request, CancellationToken ct = default);
    Task VacateStudentAsync(int studentId, CancellationToken ct = default);

    /// <summary>Bills every active boarder their room's monthly fee.</summary>
    Task<MonthlyFeesResultDto> GenerateFeesAsync(MonthlyFeesRequestDto request, CancellationToken ct = default);

    Task<List<HostelRosterItemDto>> RosterAsync(string? hostelId, string? date, CancellationToken ct = default);
    Task SaveAttendanceAsync(HostelAttendanceRequestDto request, CancellationToken ct = default);

    Task<List<HostelMealResponseDto>> MealsAsync(string? hostelId, CancellationToken ct = default);
    Task SaveMealAsync(HostelMealRequestDto request, CancellationToken ct = default);
    Task DeleteMealAsync(int id, CancellationToken ct = default);

    Task<List<HostelVisitorResponseDto>> VisitorsAsync(bool openOnly, CancellationToken ct = default);
    Task CheckInVisitorAsync(HostelVisitorRequestDto request, CancellationToken ct = default);
    Task CheckOutVisitorAsync(int id, CancellationToken ct = default);

    /// <summary>Occupancy per hostel, the monthly rent roll, and today's roll call and visitors.</summary>
    Task<HostelSummaryDto> SummaryAsync(CancellationToken ct = default);
}
