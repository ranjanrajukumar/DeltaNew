using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.Hostel;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

// /api/hostel (hostel.routes.js): every staff role reads; changes belong to the admin unless noted per endpoint.

/// <summary>/api/hostel/hostels: name, type (boys|girls|mixed), warden, address; the list adds rooms, beds and occupancy.</summary>
[Route("api/hostel/hostels")]
public sealed class HostelsController(ICrudService<Hostel> crud, IHostelService hostel) : CrudController<Hostel, HostelRequestDto>(crud)
{
    protected override string[] Fields => ["name", "type", "wardenName", "wardenPhone", "address"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await hostel.HostelsAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => hostel.DeleteHostelAsync(id, ct);
}

/// <summary>/api/hostel/rooms: hostelId, roomNo, capacity (beds), monthlyFee; the list adds hostelName and occupied.</summary>
[Route("api/hostel/rooms")]
public sealed class HostelRoomsController(ICrudService<HostelRoom> crud, IHostelService hostel) : CrudController<HostelRoom, HostelRoomRequestDto>(crud)
{
    protected override string[] Fields => ["hostelId", "roomNo", "capacity", "monthlyFee"];
    protected override string[]? WriteRoles => ["admin"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await hostel.RoomsAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => hostel.DeleteRoomAsync(id, ct);
}

/// <summary>/api/hostel: room allocation, the night roll call, the mess menu, visitors, hostel fees and the summary.</summary>
[ApiController]
[Route("api/hostel")]
public sealed class HostelController(IHostelService hostel) : ControllerBase
{
    // ---- allocation

    /// <summary>?hostelId=</summary>
    [HttpGet("allocations")]
    public async Task<IActionResult> Allocations([FromQuery] string? hostelId, CancellationToken ct) =>
        Ok(await hostel.AllocationsAsync(QueryValue.Id(hostelId), ct));

    /// <summary>{ studentId, roomId, startDate?, bedNo?, mealPlan?, localGuardian*, securityDeposit?, consentReceived?, remarks? }</summary>
    [HttpPost("allocations")]
    [RequireRole("admin")]
    public async Task<IActionResult> Allocate([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HostelAllocationRequestDto? request, CancellationToken ct)
    {
        await hostel.AllocateStudentAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }

    [HttpDelete("allocations/{studentId:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Vacate(int studentId, CancellationToken ct)
    {
        await hostel.VacateStudentAsync(studentId, ct);
        return Ok(new { ok = true });
    }

    // ---- night roll call (admins and teachers acting as wardens)

    /// <summary>?hostelId=&amp;date=</summary>
    [HttpGet("attendance")]
    public async Task<IActionResult> Roster([FromQuery] string? hostelId, [FromQuery] string? date, CancellationToken ct) =>
        Ok(await hostel.RosterAsync(hostelId, date, ct));

    /// <summary>{ date, records: [{ studentId, status: present|absent|leave }] }</summary>
    [HttpPost("attendance")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> SaveAttendance([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HostelAttendanceRequestDto? request, CancellationToken ct)
    {
        await hostel.SaveAttendanceAsync(request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    // ---- mess menu

    /// <summary>?hostelId=</summary>
    [HttpGet("meals")]
    public async Task<IActionResult> Meals([FromQuery] string? hostelId, CancellationToken ct) => Ok(await hostel.MealsAsync(hostelId, ct));

    /// <summary>{ hostelId, day: mon..sun, meal: breakfast|lunch|snacks|dinner, items }: saving the same slot again replaces it.</summary>
    [HttpPost("meals")]
    [RequireRole("admin")]
    public async Task<IActionResult> SaveMeal([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HostelMealRequestDto? request, CancellationToken ct)
    {
        await hostel.SaveMealAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }

    [HttpDelete("meals/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> DeleteMeal(int id, CancellationToken ct)
    {
        await hostel.DeleteMealAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- visitors (front desk: admins and teachers)

    /// <summary>?open=1 : only visitors still inside.</summary>
    [HttpGet("visitors")]
    public async Task<IActionResult> Visitors([FromQuery] string? open, CancellationToken ct) => Ok(await hostel.VisitorsAsync(open == "1", ct));

    /// <summary>{ studentId, visitorName, relation?, phone?, purpose? }</summary>
    [HttpPost("visitors")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> CheckIn([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HostelVisitorRequestDto? request, CancellationToken ct)
    {
        await hostel.CheckInVisitorAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { ok = true });
    }

    [HttpPost("visitors/{id:int}/checkout")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> CheckOut(int id, CancellationToken ct)
    {
        await hostel.CheckOutVisitorAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- fees and summary

    /// <summary>{ month: "YYYY-MM", dueDate? }: bills every boarder their room's monthly fee.</summary>
    [HttpPost("fees/generate")]
    [RequireRole("admin", "accountant")]
    public async Task<IActionResult> GenerateFees([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MonthlyFeesRequestDto? request, CancellationToken ct) =>
        Ok(await hostel.GenerateFeesAsync(request.OrEmpty(), ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await hostel.SummaryAsync(ct));
}
