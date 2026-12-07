using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Hostels, rooms, allocations, night roll call, the mess menu and the visitor log (EF Core).</summary>
public interface IHostelRepository
{
    // ---- hostels and rooms
    /// <summary>Hostels by name with their rooms (read-only).</summary>
    Task<List<Hostel>> HostelsWithRoomsAsync(CancellationToken ct = default);
    /// <summary>Beds in use per room id.</summary>
    Task<Dictionary<int, int>> OccupancyByRoomAsync(CancellationToken ct = default);
    Task<Hostel?> FindHostelAsync(int id, CancellationToken ct = default);
    Task<bool> HostelExistsAsync(int id, CancellationToken ct = default);
    Task<bool> HostelHasRoomsAsync(int hostelId, CancellationToken ct = default);
    void RemoveHostel(Hostel hostel);
    /// <summary>Rooms by hostel and room number with their hostel (read-only).</summary>
    Task<List<HostelRoom>> RoomsWithHostelAsync(CancellationToken ct = default);
    Task<HostelRoom?> FindRoomAsync(int id, CancellationToken ct = default);
    Task<bool> RoomHasBoardersAsync(int roomId, CancellationToken ct = default);
    void RemoveRoom(HostelRoom room);

    // ---- allocations
    /// <summary>Allocations by room with student and room (and its hostel), optionally one hostel only (read-only).</summary>
    Task<List<HostelAllocation>> AllocationsAsync(int? hostelId, CancellationToken ct = default);
    /// <summary>The room, locked for update until the transaction ends.</summary>
    Task<HostelRoom?> LockRoomAsync(int id, CancellationToken ct = default);
    Task<Hostel?> HostelAsync(int id, CancellationToken ct = default);
    /// <summary>Beds taken in the room by students other than this one.</summary>
    Task<int> BedsTakenAsync(int roomId, int exceptStudentId, CancellationToken ct = default);
    /// <summary>Whether another student already has this bed in the room.</summary>
    Task<bool> BedTakenAsync(int roomId, string bedNo, int exceptStudentId, CancellationToken ct = default);
    Task<HostelAllocation?> FindAllocationAsync(int studentId, CancellationToken ct = default);
    Task<bool> IsBoarderAsync(int studentId, CancellationToken ct = default);
    void AddAllocation(HostelAllocation row);
    void RemoveAllocation(HostelAllocation row);

    // ---- fees
    /// <summary>Rooms with a monthly fee above zero.</summary>
    Task<List<HostelRoom>> FeeRoomsAsync(CancellationToken ct = default);
    /// <summary>Active students living in the room.</summary>
    Task<List<int>> ActiveBoardersAsync(int roomId, CancellationToken ct = default);

    // ---- night roll call
    /// <summary>Active boarders of a hostel with student and room (read-only).</summary>
    Task<List<HostelAllocation>> RosterAsync(int hostelId, CancellationToken ct = default);
    Task<List<HostelAttendance>> MarksAsync(DateOnly date, IReadOnlyCollection<int> studentIds, CancellationToken ct = default);
    Task<HostelAttendance?> FindMarkAsync(int studentId, DateOnly date, CancellationToken ct = default);
    void AddMark(HostelAttendance mark);
    /// <summary>How many marks of each status were taken on the date.</summary>
    Task<Dictionary<string, int>> MarkCountsAsync(DateOnly date, CancellationToken ct = default);

    // ---- mess menu
    Task<List<HostelMeal>> MealsAsync(int? hostelId, CancellationToken ct = default);
    Task<HostelMeal?> FindMealAsync(int hostelId, string day, string meal, CancellationToken ct = default);
    Task<HostelMeal?> FindMealAsync(int id, CancellationToken ct = default);
    void AddMeal(HostelMeal meal);
    void RemoveMeal(HostelMeal meal);

    // ---- visitors
    /// <summary>The latest 200 visits (only those still inside when <paramref name="openOnly"/>) with the student (read-only).</summary>
    Task<List<HostelVisitor>> VisitorsAsync(bool openOnly, CancellationToken ct = default);
    Task<HostelVisitor?> FindVisitorAsync(int id, CancellationToken ct = default);
    void AddVisitor(HostelVisitor visitor);
    Task<int> VisitorsInsideAsync(CancellationToken ct = default);
}
