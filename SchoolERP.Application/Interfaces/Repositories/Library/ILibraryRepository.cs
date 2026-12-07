using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Books, loans, reservations, categories and library cards (EF Core).</summary>
public interface ILibraryRepository : IRepository<Book>
{
    /// <summary>Every book by title with its category (read-only).</summary>
    Task<List<Book>> BooksWithCategoryAsync(CancellationToken ct = default);

    /// <summary>The book, tracked and row-locked (UPDLOCK) until the open transaction ends.</summary>
    Task<Book?> LockBookAsync(int id, CancellationToken ct = default);

    // ---- loans
    /// <summary>Loans newest first (only those not returned when <paramref name="open"/>), with book and student (read-only).</summary>
    Task<List<BookIssue>> IssuesAsync(bool open, CancellationToken ct = default);
    Task<BookIssue?> LockIssueAsync(int id, CancellationToken ct = default);
    void AddIssue(BookIssue issue);
    /// <summary>Returned loans that carried a fine, with their book (read-only).</summary>
    Task<List<BookIssue>> FinedReturnsAsync(CancellationToken ct = default);
    /// <summary>Every loan with its student, oldest first (read-only).</summary>
    Task<List<BookIssue>> IssuesWithStudentAsync(CancellationToken ct = default);
    /// <summary>Every loan (no joins, read-only).</summary>
    Task<List<BookIssue>> AllIssuesAsync(CancellationToken ct = default);
    Task<int> OpenIssueCountAsync(int studentId, CancellationToken ct = default);
    Task<bool> HasOpenIssueAsync(int bookId, int studentId, CancellationToken ct = default);
    /// <summary>The five most borrowed books: (title, loans).</summary>
    Task<List<(string Title, int Loans)>> MostBorrowedAsync(CancellationToken ct = default);

    // ---- reservations
    /// <summary>Reservations oldest first with book and student, optionally of one status (read-only).</summary>
    Task<List<BookReservation>> ReservationsAsync(string? status, CancellationToken ct = default);
    /// <summary>A book's active reservations, oldest first, tracked.</summary>
    Task<List<BookReservation>> QueueAsync(int bookId, CancellationToken ct = default);
    Task<bool> HasActiveReservationAsync(int bookId, int studentId, CancellationToken ct = default);
    Task<int> ActiveReservationCountAsync(CancellationToken ct = default);
    Task<BookReservation?> FindReservationAsync(int id, CancellationToken ct = default);
    void AddReservation(BookReservation reservation);

    // ---- categories
    /// <summary>Categories by name with their books (read-only).</summary>
    Task<List<LibraryCategory>> CategoriesWithBooksAsync(CancellationToken ct = default);
    Task<LibraryCategory?> FindCategoryAsync(int id, CancellationToken ct = default);
    Task<bool> CategoryHasBooksAsync(int id, CancellationToken ct = default);
    void RemoveCategory(LibraryCategory category);

    // ---- library cards
    /// <summary>Cards by card number with their student (read-only).</summary>
    Task<List<LibraryMembership>> MembershipsAsync(CancellationToken ct = default);
    Task<LibraryMembership?> FindMembershipAsync(int id, CancellationToken ct = default);
    Task<LibraryMembership?> MembershipOfStudentAsync(int studentId, CancellationToken ct = default);
    /// <summary>The highest card id ever used (deleted cards included), for numbering.</summary>
    Task<int?> MaxMembershipIdAsync(CancellationToken ct = default);
    Task<bool> CardNoExistsAsync(string cardNo, CancellationToken ct = default);
    void AddMembership(LibraryMembership card);
    void RemoveMembership(LibraryMembership card);
}
