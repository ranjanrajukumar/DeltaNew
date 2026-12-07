using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Hostel;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Hostel;

/// <summary>
/// Boarding (the Node app's hostel.service.js): hostels and rooms with their occupancy, putting students in rooms within each
/// room's beds and the hostel's gender, monthly hostel fees, the night roll call, the mess menu, and the visitor log.
/// </summary>
public sealed partial class HostelService(
    IHostelRepository hostels, IStudentRepository students, IFeeBilling billing, IUnitOfWork unitOfWork) : IHostelService
{
    private static readonly string[] Days = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"];
    private static readonly string[] Meals = ["breakfast", "lunch", "snacks", "dinner"];
    private static readonly string[] RollCall = ["present", "absent", "leave"];
    private static readonly string[] MealPlans = ["veg", "non_veg", "jain", "other"];

    private static string NameOf(Student s) => $"{s.FirstName} {s.LastName}";

    // ---------------------------------------------------------------- hostels and rooms

    public async Task<List<HostelResponseDto>> HostelsAsync(CancellationToken ct = default)
    {
        var occupied = await hostels.OccupancyByRoomAsync(ct);
        return (await hostels.HostelsWithRoomsAsync(ct)).Select(h => new HostelResponseDto(
            h.Id, h.Name, h.Type, h.WardenName, h.WardenPhone, h.Address,
            RoomCount: h.HostelRooms.Count,
            Capacity: h.HostelRooms.Sum(r => r.Capacity),
            Occupied: h.HostelRooms.Sum(r => occupied.GetValueOrDefault(r.Id))).WithAudit(h)).ToList();
    }

    public async Task DeleteHostelAsync(int id, CancellationToken ct = default)
    {
        var hostel = await hostels.FindHostelAsync(id, ct) ?? throw HttpException.NotFound("Hostel not found");
        if (await hostels.HostelHasRoomsAsync(id, ct)) throw HttpException.Conflict("Delete this hostel's rooms first");
        hostels.RemoveHostel(hostel);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<List<HostelRoomResponseDto>> RoomsAsync(CancellationToken ct = default)
    {
        var occupied = await hostels.OccupancyByRoomAsync(ct);
        return (await hostels.RoomsWithHostelAsync(ct)).Select(r => new HostelRoomResponseDto(
            r.Id, r.HostelId, r.RoomNo, r.Capacity, r.MonthlyFee, r.Hostel!.Name, occupied.GetValueOrDefault(r.Id)).WithAudit(r)).ToList();
    }

    public async Task DeleteRoomAsync(int id, CancellationToken ct = default)
    {
        var room = await hostels.FindRoomAsync(id, ct) ?? throw HttpException.NotFound("Room not found");
        if (await hostels.RoomHasBoardersAsync(id, ct)) throw HttpException.Conflict("Students are allocated to this room");
        hostels.RemoveRoom(room);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- allocations

    public async Task<List<HostelAllocationResponseDto>> AllocationsAsync(int? hostelId, CancellationToken ct = default) =>
        (await hostels.AllocationsAsync(hostelId, ct)).Select(a => new HostelAllocationResponseDto(
            a.StudentId, NameOf(a.Student!), a.Student!.AdmissionNo, a.RoomId, a.HostelRoom!.RoomNo, a.HostelRoom.HostelId, a.HostelRoom.Hostel!.Name,
            a.HostelRoom.MonthlyFee, a.StartDate, a.BedNo, a.MealPlan, a.LocalGuardianName, a.LocalGuardianPhone, a.LocalGuardianRelation,
            a.SecurityDeposit, a.ConsentReceived, a.Remarks)).ToList();

    /// <summary>Text trimmed, null when empty, refused when too long.</summary>
    private static string? Text(string? value, int max, string label)
    {
        var t = (value ?? "").Trim();
        if (t.Length > max) throw HttpException.BadRequest($"{label} must be {max} characters or fewer");
        return t == "" ? null : t;
    }

    private sealed record Boarding(
        string? BedNo, string? MealPlan, string? GuardianName, string? GuardianPhone, string? GuardianRelation, decimal? Deposit, bool Consent, string? Remarks);

    /// <summary>The boarding details recorded with a bed; everything is optional but checked when given.</summary>
    private static Boarding BoardingDetails(HostelAllocationRequestDto r)
    {
        var phone = Text(r.LocalGuardianPhone, 20, "Local guardian phone");
        if (phone is not null && !Phone().IsMatch(phone)) throw HttpException.BadRequest("Local guardian phone is invalid");
        var mealPlan = Text(r.MealPlan, 20, "Meal plan");
        if (mealPlan is not null && !MealPlans.Contains(mealPlan)) throw HttpException.BadRequest("Meal plan is invalid");
        decimal? deposit = null;
        if (!string.IsNullOrEmpty(r.SecurityDeposit))
        {
            var n = Body.AsNumber(JsonValue.Create(r.SecurityDeposit));
            if (!(n >= 0) || n > (double)decimal.MaxValue) throw HttpException.BadRequest("Security deposit must be zero or more");
            deposit = (decimal)n!.Value;
        }
        return new Boarding(
            Text(r.BedNo, 20, "Bed number"), mealPlan, Text(r.LocalGuardianName, 100, "Local guardian name"), phone,
            Text(r.LocalGuardianRelation, 40, "Local guardian relation"), deposit, r.ConsentReceived == true, Text(r.Remarks, 255, "Remarks"));
    }

    /// <summary>
    /// Puts a student in a room (or moves them). The room's beds are counted under a row lock, a boys'/girls' hostel only takes
    /// students of the matching gender, and a numbered bed belongs to one student.
    /// </summary>
    public async Task AllocateStudentAsync(HostelAllocationRequestDto request, CancellationToken ct = default)
    {
        if (request.StudentId is not { } studentId || studentId == 0 || request.RoomId is not { } roomId || roomId == 0)
            throw HttpException.BadRequest("Student and room are required");
        var details = BoardingDetails(request);

        await unitOfWork.InTransactionAsync(async () =>
        {
            var student = await students.GetAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
            if (student.Status != "active") throw HttpException.Conflict("Only active students can live in the hostel");
            var room = await hostels.LockRoomAsync(roomId, ct) ?? throw HttpException.NotFound("Room not found");
            var hostel = await hostels.HostelAsync(room.HostelId, ct);
            var required = hostel?.Type switch { "boys" => "male", "girls" => "female", _ => null };
            if (required is not null && student.Gender != required) throw HttpException.Conflict($"{hostel!.Name} only takes {required} students");
            if (await hostels.BedsTakenAsync(roomId, student.Id, ct) >= room.Capacity)
                throw HttpException.Conflict($"Room {room.RoomNo} is full ({room.Capacity} beds)");
            if (details.BedNo is { } bed && await hostels.BedTakenAsync(roomId, bed, student.Id, ct))
                throw HttpException.Conflict($"Bed {bed} in room {room.RoomNo} is already taken");

            var row = await hostels.FindAllocationAsync(student.Id, ct);
            if (row is null) hostels.AddAllocation(row = new HostelAllocation { StudentId = student.Id });
            row.RoomId = roomId;
            row.StartDate = request.StartDate;
            row.BedNo = details.BedNo;
            row.MealPlan = details.MealPlan;
            row.LocalGuardianName = details.GuardianName;
            row.LocalGuardianPhone = details.GuardianPhone;
            row.LocalGuardianRelation = details.GuardianRelation;
            row.SecurityDeposit = details.Deposit;
            row.ConsentReceived = details.Consent;
            row.Remarks = details.Remarks;
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task VacateStudentAsync(int studentId, CancellationToken ct = default)
    {
        var row = await hostels.FindAllocationAsync(studentId, ct) ?? throw HttpException.NotFound("Student is not in the hostel");
        hostels.RemoveAllocation(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- fees

    /// <summary>Bills each active boarder their room's monthly fee through the normal fee flow; running it twice never double-bills.</summary>
    public async Task<MonthlyFeesResultDto> GenerateFeesAsync(MonthlyFeesRequestDto request, CancellationToken ct = default)
    {
        var month = request.Month ?? "";
        if (!Month().IsMatch(month)) throw HttpException.BadRequest("month must be YYYY-MM");
        var title = $"Hostel {month}";
        int created = 0, skipped = 0;
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var room in await hostels.FeeRoomsAsync(ct))
            {
                var boarders = await hostels.ActiveBoardersAsync(room.Id, ct);
                if (boarders.Count == 0) continue;
                var (c, s) = await billing.BillStudentsAsync(boarders, title, room.MonthlyFee, request.DueDate, ct);
                created += c;
                skipped += s;
            }
            return true;
        }, ct);
        return new MonthlyFeesResultDto(title, created, skipped);
    }

    // ---------------------------------------------------------------- night roll call

    /// <summary>Everyone living in a hostel with their mark for one date (null = not marked yet), in room order.</summary>
    public async Task<List<HostelRosterItemDto>> RosterAsync(string? hostelId, string? date, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(hostelId) || string.IsNullOrEmpty(date)) throw HttpException.BadRequest("hostelId and date are required");
        var day = Body.AsDate(date) ?? throw HttpException.BadRequest("Invalid value in the request");
        var boarders = await hostels.RosterAsync(int.TryParse(hostelId, out var h) ? h : -1, ct);
        var marks = (await hostels.MarksAsync(day, boarders.Select(b => b.StudentId).ToList(), ct)).ToDictionary(m => m.StudentId, m => m.Status);
        return boarders
            .OrderBy(b => b.HostelRoom!.RoomNo, NaturalOrder.Instance)
            .Select(b => new HostelRosterItemDto(b.StudentId, NameOf(b.Student!), b.Student!.AdmissionNo, b.HostelRoom!.RoomNo, marks.GetValueOrDefault(b.StudentId)))
            .ToList();
    }

    public async Task SaveAttendanceAsync(HostelAttendanceRequestDto request, CancellationToken ct = default)
    {
        if (request.Date is not { } date) throw HttpException.BadRequest("date is required");
        var records = request.Records ?? [];
        if (records.Any(r => !RollCall.Contains(r?.Status))) throw HttpException.BadRequest("Status must be present, absent or leave");
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var r in records)
            {
                var studentId = r!.StudentId ?? throw HttpException.BadRequest("Invalid value in the request");
                var mark = await hostels.FindMarkAsync(studentId, date, ct);
                if (mark is null) hostels.AddMark(mark = new HostelAttendance { StudentId = studentId, Date = date });
                mark.Status = r.Status!;
                await unitOfWork.SaveChangesAsync(ct);
            }
            return true;
        }, ct);
    }

    // ---------------------------------------------------------------- mess menu

    /// <summary>The menu in week order (mon..sun), then meal order (breakfast..dinner).</summary>
    public async Task<List<HostelMealResponseDto>> MealsAsync(string? hostelId, CancellationToken ct = default)
    {
        int? id = string.IsNullOrEmpty(hostelId) ? null : int.TryParse(hostelId, out var h) ? h : -1;
        return (await hostels.MealsAsync(id, ct))
            .OrderBy(m => Array.IndexOf(Days, m.Day)).ThenBy(m => Array.IndexOf(Meals, m.Meal)) // a stable sort keeps hostel order within a slot
            .Select(m => new HostelMealResponseDto(m.Id, m.HostelId, m.Day, m.Meal, m.Items).WithAudit(m))
            .ToList();
    }

    /// <summary>One menu entry per hostel, day and meal; saving again replaces it.</summary>
    public async Task SaveMealAsync(HostelMealRequestDto request, CancellationToken ct = default)
    {
        var items = (request.Items ?? "").Trim();
        if (request.HostelId is not { } hostelId || hostelId == 0 || !Days.Contains(request.Day) || !Meals.Contains(request.Meal) || items == "")
            throw HttpException.BadRequest("Hostel, day, meal and items are required");
        if (!await hostels.HostelExistsAsync(hostelId, ct)) throw HttpException.NotFound("Hostel not found");
        var entry = await hostels.FindMealAsync(hostelId, request.Day!, request.Meal!, ct);
        if (entry is null) hostels.AddMeal(entry = new HostelMeal { HostelId = hostelId, Day = request.Day!, Meal = request.Meal! });
        entry.Items = items;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteMealAsync(int id, CancellationToken ct = default)
    {
        var entry = await hostels.FindMealAsync(id, ct) ?? throw HttpException.NotFound("Menu entry not found");
        hostels.RemoveMeal(entry);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- visitors

    public async Task<List<HostelVisitorResponseDto>> VisitorsAsync(bool openOnly, CancellationToken ct = default) =>
        (await hostels.VisitorsAsync(openOnly, ct)).Select(v => new HostelVisitorResponseDto(
            v.Id, v.StudentId, v.VisitorName, v.Relation, v.Phone, v.Purpose, v.CheckIn, v.CheckOut, NameOf(v.Student!), v.Student!.AdmissionNo).WithAudit(v))
        .ToList();

    public async Task CheckInVisitorAsync(HostelVisitorRequestDto request, CancellationToken ct = default)
    {
        var name = (request.VisitorName ?? "").Trim();
        if (request.StudentId is not { } studentId || studentId == 0 || name == "") throw HttpException.BadRequest("Student and visitor name are required");
        if (!await hostels.IsBoarderAsync(studentId, ct)) throw HttpException.Conflict("That student does not live in the hostel");
        static string? Opt(string? v) => string.IsNullOrEmpty(v) ? null : v;
        hostels.AddVisitor(new HostelVisitor
        {
            StudentId = studentId, VisitorName = name, Relation = Opt(request.Relation), Phone = Opt(request.Phone), Purpose = Opt(request.Purpose),
            CheckIn = DateTime.UtcNow,
        });
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task CheckOutVisitorAsync(int id, CancellationToken ct = default)
    {
        var visitor = await hostels.FindVisitorAsync(id, ct) ?? throw HttpException.NotFound("Visit not found");
        if (visitor.CheckOut is not null) throw HttpException.Conflict("Visitor already checked out");
        visitor.CheckOut = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- summary

    public async Task<HostelSummaryDto> SummaryAsync(CancellationToken ct = default)
    {
        var hostelRows = await HostelsAsync(ct);
        var rooms = await RoomsAsync(ct);
        var boarders = await hostels.AllocationsAsync(null, ct);
        var marks = await hostels.MarkCountsAsync(Clock.Today(), ct);
        return new HostelSummaryDto(
            Boarders: boarders.Count,
            Hostels: hostelRows,
            FullRooms: rooms.Count(r => r.Occupied >= r.Capacity),
            EmptyRooms: rooms.Count(r => r.Occupied == 0),
            // Node: .reduce(...).toFixed(2), so the rent roll is text with two decimals
            MonthlyIncome: boarders.Sum(b => b.HostelRoom!.MonthlyFee).ToString("0.00", CultureInfo.InvariantCulture),
            VisitorsInside: await hostels.VisitorsInsideAsync(ct),
            Today: new HostelRollCallCountsDto(marks.GetValueOrDefault("present"), marks.GetValueOrDefault("absent"), marks.GetValueOrDefault("leave")));
    }

    /// <summary>localeCompare(..., { numeric: true }): "2" before "10", "A2" before "A10".</summary>
    private sealed partial class NaturalOrder : IComparer<string>
    {
        public static readonly NaturalOrder Instance = new();

        public int Compare(string? x, string? y)
        {
            var a = Parts().Matches(x ?? "");
            var b = Parts().Matches(y ?? "");
            for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
            {
                var (pa, pb) = (a[i].Value, b[i].Value);
                var c = char.IsDigit(pa[0]) && char.IsDigit(pb[0]) && decimal.TryParse(pa, out var na) && decimal.TryParse(pb, out var nb)
                    ? na.CompareTo(nb)
                    : string.Compare(pa, pb, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase);
                if (c != 0) return c;
            }
            return a.Count.CompareTo(b.Count);
        }

        [GeneratedRegex(@"\d+|\D+")]
        private static partial Regex Parts();
    }

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex Month();
}
