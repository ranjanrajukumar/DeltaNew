using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Library;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

/// <summary>/api/library: books, loans and fines, reservations, library cards, borrowers and the summary (library.routes.js; admin).</summary>
[ApiController]
[Route("api/library")]
[RequireRole("admin")]
public sealed class LibraryController(ILibraryService library) : ControllerBase
{
    // ---- books

    [HttpGet("books")]
    public async Task<IActionResult> Books(CancellationToken ct) => Ok(await library.BooksAsync(ct));

    /// <summary>{ title, author?, categoryId?, isbn?, copies? }</summary>
    [HttpPost("books")]
    public async Task<IActionResult> CreateBook([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryBookRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await library.CreateBookAsync(request.OrEmpty(), ct) });

    /// <summary>{ title?, author?, categoryId?, isbn?, copies? } : copies never drops below what is on loan.</summary>
    [HttpPut("books/{id:int}")]
    public async Task<IActionResult> UpdateBook(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryBookRequestDto? request, CancellationToken ct)
    {
        await library.UpdateBookAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("books/{id:int}")]
    public async Task<IActionResult> DeleteBook(int id, CancellationToken ct)
    {
        await library.DeleteBookAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- loans

    /// <summary>?open=1 : only loans not yet returned.</summary>
    [HttpGet("issues")]
    public async Task<IActionResult> Issues([FromQuery] string? open, CancellationToken ct) => Ok(await library.IssuesAsync(!string.IsNullOrEmpty(open), ct));

    /// <summary>{ bookId, studentId, days? }</summary>
    [HttpPost("issues")]
    public async Task<IActionResult> Issue([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryIssueRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await library.IssueAsync(request.OrEmpty(), ct) });

    /// <summary>Bills fines from earlier returns that were never charged.</summary>
    [HttpPost("issues/bill-fines")]
    public async Task<IActionResult> BillFines(CancellationToken ct) => Ok(await library.BillPastFinesAsync(ct));

    [HttpPost("issues/{id:int}/return")]
    public async Task<IActionResult> Return(int id, CancellationToken ct) => Ok(await library.ReturnAsync(id, ct));

    // ---- reservations

    /// <summary>?status=active|fulfilled|cancelled</summary>
    [HttpGet("reservations")]
    public async Task<IActionResult> Reservations([FromQuery] string? status, CancellationToken ct) => Ok(await library.ReservationsAsync(status, ct));

    /// <summary>{ bookId, studentId }</summary>
    [HttpPost("reservations")]
    public async Task<IActionResult> Reserve([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryReservationRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await library.ReserveAsync(request.OrEmpty(), ct) });

    [HttpPost("reservations/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await library.CancelReservationAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- library cards

    [HttpGet("memberships")]
    public async Task<IActionResult> Memberships(CancellationToken ct) => Ok(await library.MembershipsAsync(ct));

    /// <summary>{ studentId, memberSince?, validUntil?, maxBooks?, status?, notes? }</summary>
    [HttpPost("memberships")]
    public async Task<IActionResult> CreateMembership([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryMembershipRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await library.CreateMembershipAsync(request.OrEmpty(), ct) });

    /// <summary>{ memberSince?, validUntil?, maxBooks?, status?, notes? } : the student on a card never changes.</summary>
    [HttpPut("memberships/{id:int}")]
    public async Task<IActionResult> UpdateMembership(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LibraryMembershipRequestDto? request, CancellationToken ct)
    {
        await library.UpdateMembershipAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("memberships/{id:int}")]
    public async Task<IActionResult> DeleteMembership(int id, CancellationToken ct)
    {
        await library.DeleteMembershipAsync(id, ct);
        return Ok(new { ok = true });
    }

    // ---- reports

    /// <summary>Every student who has ever borrowed, with loans, overdue books and fines.</summary>
    [HttpGet("members")]
    public async Task<IActionResult> Members(CancellationToken ct) => Ok(await library.MembersAsync(ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await library.SummaryAsync(ct));
}

/// <summary>/api/library/categories (crudRouter: name; the list carries book counts; a category in use cannot be deleted).</summary>
[Route("api/library/categories")]
[RequireRole("admin")]
public sealed class LibraryCategoriesController(Application.Interfaces.Services.ICrudService<LibraryCategory> crud, ILibraryService library)
    : CrudController<LibraryCategory, LibraryCategoryRequestDto>(crud)
{
    protected override string[] Fields => ["name"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await library.CategoriesAsync(ct);
    protected override Task DeleteAsync(int id, CancellationToken ct) => library.DeleteCategoryAsync(id, ct);
}
