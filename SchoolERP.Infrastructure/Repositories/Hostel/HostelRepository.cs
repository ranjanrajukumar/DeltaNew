using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class HostelRepository(ApplicationDbContext db) : IHostelRepository
{
    private DbSet<HostelAllocation> Allocations => db.Set<HostelAllocation>();

    // ---------------------------------------------------------------- hostels and rooms

    public Task<List<Hostel>> HostelsWithRoomsAsync(CancellationToken ct = default) =>
        db.Set<Hostel>().AsNoTracking().Include(h => h.HostelRooms).OrderBy(h => h.Name).ToListAsync(ct);

    public async Task<Dictionary<int, int>> OccupancyByRoomAsync(CancellationToken ct = default) =>
        (await Allocations.GroupBy(a => a.RoomId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
        .ToDictionary(x => x.Key, x => x.Count);

    public Task<Hostel?> FindHostelAsync(int id, CancellationToken ct = default) => db.Set<Hostel>().FirstOrDefaultAsync(h => h.Id == id, ct);

    public Task<bool> HostelExistsAsync(int id, CancellationToken ct = default) => db.Set<Hostel>().AnyAsync(h => h.Id == id, ct);

    public Task<bool> HostelHasRoomsAsync(int hostelId, CancellationToken ct = default) =>
        db.Set<HostelRoom>().AnyAsync(r => r.HostelId == hostelId, ct);

    public void RemoveHostel(Hostel hostel) => db.Set<Hostel>().Remove(hostel);

    public Task<List<HostelRoom>> RoomsWithHostelAsync(CancellationToken ct = default) =>
        db.Set<HostelRoom>().AsNoTracking().Include(r => r.Hostel).Where(r => r.Hostel != null)
            .OrderBy(r => r.HostelId).ThenBy(r => r.RoomNo).ToListAsync(ct);

    public Task<HostelRoom?> FindRoomAsync(int id, CancellationToken ct = default) => db.Set<HostelRoom>().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> RoomHasBoardersAsync(int roomId, CancellationToken ct = default) => Allocations.AnyAsync(a => a.RoomId == roomId, ct);

    public void RemoveRoom(HostelRoom room) => db.Set<HostelRoom>().Remove(room);

    // ---------------------------------------------------------------- allocations

    public Task<List<HostelAllocation>> AllocationsAsync(int? hostelId, CancellationToken ct = default) =>
        Allocations.AsNoTracking().Include(a => a.Student).Include(a => a.HostelRoom).ThenInclude(r => r!.Hostel)
            .Where(a => a.Student != null && a.HostelRoom != null && a.HostelRoom.Hostel != null && (hostelId == null || a.HostelRoom.HostelId == hostelId))
            .OrderBy(a => a.RoomId).ThenBy(a => a.Id).ToListAsync(ct);

    public Task<HostelRoom?> LockRoomAsync(int id, CancellationToken ct = default) =>
        db.Set<HostelRoom>().FromSql($"SELECT * FROM hostel_rooms WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<Hostel?> HostelAsync(int id, CancellationToken ct = default) => db.Set<Hostel>().AsNoTracking().FirstOrDefaultAsync(h => h.Id == id, ct);

    public Task<int> BedsTakenAsync(int roomId, int exceptStudentId, CancellationToken ct = default) =>
        Allocations.CountAsync(a => a.RoomId == roomId && a.StudentId != exceptStudentId, ct);

    public Task<bool> BedTakenAsync(int roomId, string bedNo, int exceptStudentId, CancellationToken ct = default) =>
        Allocations.AnyAsync(a => a.RoomId == roomId && a.BedNo == bedNo && a.StudentId != exceptStudentId, ct);

    public Task<HostelAllocation?> FindAllocationAsync(int studentId, CancellationToken ct = default) =>
        Allocations.FirstOrDefaultAsync(a => a.StudentId == studentId, ct);

    public Task<bool> IsBoarderAsync(int studentId, CancellationToken ct = default) => Allocations.AnyAsync(a => a.StudentId == studentId, ct);

    public void AddAllocation(HostelAllocation row) => Allocations.Add(row);

    public void RemoveAllocation(HostelAllocation row) => Allocations.Remove(row);

    // ---------------------------------------------------------------- fees

    public Task<List<HostelRoom>> FeeRoomsAsync(CancellationToken ct = default) =>
        db.Set<HostelRoom>().AsNoTracking().Where(r => r.MonthlyFee > 0).OrderBy(r => r.Id).ToListAsync(ct);

    public Task<List<int>> ActiveBoardersAsync(int roomId, CancellationToken ct = default) =>
        Allocations.Where(a => a.RoomId == roomId && a.Student != null && a.Student.Status == "active").Select(a => a.StudentId).ToListAsync(ct);

    // ---------------------------------------------------------------- night roll call

    public Task<List<HostelAllocation>> RosterAsync(int hostelId, CancellationToken ct = default) =>
        Allocations.AsNoTracking().Include(a => a.Student).Include(a => a.HostelRoom)
            .Where(a => a.Student != null && a.Student.Status == "active" && a.HostelRoom != null && a.HostelRoom.HostelId == hostelId)
            .ToListAsync(ct);

    public Task<List<HostelAttendance>> MarksAsync(DateOnly date, IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        db.Set<HostelAttendance>().AsNoTracking().Where(m => m.Date == date && studentIds.Contains(m.StudentId)).ToListAsync(ct);

    public Task<HostelAttendance?> FindMarkAsync(int studentId, DateOnly date, CancellationToken ct = default) =>
        db.Set<HostelAttendance>().FirstOrDefaultAsync(m => m.StudentId == studentId && m.Date == date, ct);

    public void AddMark(HostelAttendance mark) => db.Set<HostelAttendance>().Add(mark);

    public async Task<Dictionary<string, int>> MarkCountsAsync(DateOnly date, CancellationToken ct = default) =>
        (await db.Set<HostelAttendance>().Where(m => m.Date == date).GroupBy(m => m.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
        .ToDictionary(x => x.Key, x => x.Count);

    // ---------------------------------------------------------------- mess menu

    public Task<List<HostelMeal>> MealsAsync(int? hostelId, CancellationToken ct = default) =>
        db.Set<HostelMeal>().AsNoTracking().Where(m => hostelId == null || m.HostelId == hostelId)
            .OrderBy(m => m.HostelId).ThenBy(m => m.Id).ToListAsync(ct);

    public Task<HostelMeal?> FindMealAsync(int hostelId, string day, string meal, CancellationToken ct = default) =>
        db.Set<HostelMeal>().FirstOrDefaultAsync(m => m.HostelId == hostelId && m.Day == day && m.Meal == meal, ct);

    public Task<HostelMeal?> FindMealAsync(int id, CancellationToken ct = default) => db.Set<HostelMeal>().FirstOrDefaultAsync(m => m.Id == id, ct);

    public void AddMeal(HostelMeal meal) => db.Set<HostelMeal>().Add(meal);

    public void RemoveMeal(HostelMeal meal) => db.Set<HostelMeal>().Remove(meal);

    // ---------------------------------------------------------------- visitors

    public Task<List<HostelVisitor>> VisitorsAsync(bool openOnly, CancellationToken ct = default) =>
        db.Set<HostelVisitor>().AsNoTracking().Include(v => v.Student)
            .Where(v => v.Student != null && (!openOnly || v.CheckOut == null))
            .OrderByDescending(v => v.CheckIn).Take(200).ToListAsync(ct);

    public Task<HostelVisitor?> FindVisitorAsync(int id, CancellationToken ct = default) =>
        db.Set<HostelVisitor>().FirstOrDefaultAsync(v => v.Id == id, ct);

    public void AddVisitor(HostelVisitor visitor) => db.Set<HostelVisitor>().Add(visitor);

    public Task<int> VisitorsInsideAsync(CancellationToken ct = default) => db.Set<HostelVisitor>().CountAsync(v => v.CheckOut == null, ct);
}
