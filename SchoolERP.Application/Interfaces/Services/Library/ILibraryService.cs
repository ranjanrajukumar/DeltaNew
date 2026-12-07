using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Library;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>The library: books, loans and fines, reservations, categories, cards, members and the summary (library/*.service.js).</summary>
public interface ILibraryService
{
    Task<List<JsonObject>> BooksAsync(CancellationToken ct = default);
    Task<int> CreateBookAsync(LibraryBookRequestDto request, CancellationToken ct = default);
    Task UpdateBookAsync(int id, LibraryBookRequestDto request, CancellationToken ct = default);
    Task DeleteBookAsync(int id, CancellationToken ct = default);

    Task<List<object>> IssuesAsync(bool open, CancellationToken ct = default);
    /// <summary>{ bookId, studentId, days? }: lends a copy; returns the loan id.</summary>
    Task<int> IssueAsync(LibraryIssueRequestDto request, CancellationToken ct = default);
    /// <summary>Closes a loan and bills any late fine: { fine, lateDays, billed }.</summary>
    Task<object> ReturnAsync(int issueId, CancellationToken ct = default);
    /// <summary>Bills fines from returns that were never charged: { created, skipped }.</summary>
    Task<object> BillPastFinesAsync(CancellationToken ct = default);

    Task<List<object>> ReservationsAsync(string? status, CancellationToken ct = default);
    Task<int> ReserveAsync(LibraryReservationRequestDto request, CancellationToken ct = default);
    Task CancelReservationAsync(int id, CancellationToken ct = default);

    Task<List<object>> CategoriesAsync(CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);

    Task<List<object>> MembershipsAsync(CancellationToken ct = default);
    Task<int> CreateMembershipAsync(LibraryMembershipRequestDto request, CancellationToken ct = default);
    Task UpdateMembershipAsync(int id, LibraryMembershipRequestDto request, CancellationToken ct = default);
    Task DeleteMembershipAsync(int id, CancellationToken ct = default);

    Task<List<object>> MembersAsync(CancellationToken ct = default);
    Task<object> SummaryAsync(CancellationToken ct = default);
}
