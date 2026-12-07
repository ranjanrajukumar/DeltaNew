using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class LibraryRepository(ApplicationDbContext db) : Repository<Book>(db), ILibraryRepository
{
    private DbSet<BookIssue> Issues => Db.Set<BookIssue>();
    private DbSet<BookReservation> Reservations => Db.Set<BookReservation>();
    private DbSet<LibraryMembership> Cards => Db.Set<LibraryMembership>();

    public Task<List<Book>> BooksWithCategoryAsync(CancellationToken ct = default) =>
        Read.Include(b => b.LibraryCategory).OrderBy(b => b.Title).ToListAsync(ct);

    public Task<Book?> LockBookAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM books WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<List<BookIssue>> IssuesAsync(bool open, CancellationToken ct = default) =>
        Issues.AsNoTracking().Include(i => i.Book).Include(i => i.Student)
            .Where(i => i.Book != null && i.Student != null && (!open || i.ReturnedOn == null))
            .OrderByDescending(i => i.Id).ToListAsync(ct);

    public Task<BookIssue?> LockIssueAsync(int id, CancellationToken ct = default) =>
        Issues.FromSql($"SELECT * FROM book_issues WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public void AddIssue(BookIssue issue) => Issues.Add(issue);

    public Task<List<BookIssue>> FinedReturnsAsync(CancellationToken ct = default) =>
        Issues.AsNoTracking().Include(i => i.Book).Where(i => i.ReturnedOn != null && i.Fine > 0 && i.Book != null).OrderBy(i => i.Id).ToListAsync(ct);

    public Task<List<BookIssue>> IssuesWithStudentAsync(CancellationToken ct = default) =>
        Issues.AsNoTracking().Include(i => i.Student).Where(i => i.Student != null).OrderBy(i => i.Id).ToListAsync(ct);

    public Task<List<BookIssue>> AllIssuesAsync(CancellationToken ct = default) => Issues.AsNoTracking().ToListAsync(ct);

    public Task<int> OpenIssueCountAsync(int studentId, CancellationToken ct = default) =>
        Issues.CountAsync(i => i.StudentId == studentId && i.ReturnedOn == null, ct);

    public Task<bool> HasOpenIssueAsync(int bookId, int studentId, CancellationToken ct = default) =>
        Issues.AnyAsync(i => i.BookId == bookId && i.StudentId == studentId && i.ReturnedOn == null, ct);

    public async Task<List<(string Title, int Loans)>> MostBorrowedAsync(CancellationToken ct = default) =>
        (await Issues.Where(i => i.Book != null).GroupBy(i => new { i.BookId, i.Book!.Title })
            .Select(g => new { g.Key.Title, Loans = g.Count() }).OrderByDescending(x => x.Loans).Take(5).ToListAsync(ct))
        .Select(x => (x.Title, x.Loans)).ToList();

    public Task<List<BookReservation>> ReservationsAsync(string? status, CancellationToken ct = default) =>
        Reservations.AsNoTracking().Include(r => r.Book).Include(r => r.Student)
            .Where(r => r.Book != null && r.Student != null && (status == null || r.Status == status))
            .OrderBy(r => r.Id).ToListAsync(ct);

    public Task<List<BookReservation>> QueueAsync(int bookId, CancellationToken ct = default) =>
        Reservations.Where(r => r.BookId == bookId && r.Status == "active").OrderBy(r => r.Id).ToListAsync(ct);

    public Task<bool> HasActiveReservationAsync(int bookId, int studentId, CancellationToken ct = default) =>
        Reservations.AnyAsync(r => r.BookId == bookId && r.StudentId == studentId && r.Status == "active", ct);

    public Task<int> ActiveReservationCountAsync(CancellationToken ct = default) => Reservations.CountAsync(r => r.Status == "active", ct);

    public Task<BookReservation?> FindReservationAsync(int id, CancellationToken ct = default) => Reservations.FirstOrDefaultAsync(r => r.Id == id, ct);

    public void AddReservation(BookReservation reservation) => Reservations.Add(reservation);

    public Task<List<LibraryCategory>> CategoriesWithBooksAsync(CancellationToken ct = default) =>
        Db.Set<LibraryCategory>().AsNoTracking().Include(c => c.Books).OrderBy(c => c.Name).ToListAsync(ct);

    public Task<LibraryCategory?> FindCategoryAsync(int id, CancellationToken ct = default) =>
        Db.Set<LibraryCategory>().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> CategoryHasBooksAsync(int id, CancellationToken ct = default) => Set.AnyAsync(b => b.CategoryId == id, ct);

    public void RemoveCategory(LibraryCategory category) => Db.Set<LibraryCategory>().Remove(category);

    public Task<List<LibraryMembership>> MembershipsAsync(CancellationToken ct = default) =>
        Cards.AsNoTracking().Include(c => c.Student).Where(c => c.Student != null).OrderBy(c => c.CardNo).ToListAsync(ct);

    public Task<LibraryMembership?> FindMembershipAsync(int id, CancellationToken ct = default) => Cards.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<LibraryMembership?> MembershipOfStudentAsync(int studentId, CancellationToken ct = default) =>
        Cards.AsNoTracking().FirstOrDefaultAsync(c => c.StudentId == studentId, ct);

    public Task<int?> MaxMembershipIdAsync(CancellationToken ct = default) => Cards.IgnoreQueryFilters().MaxAsync(c => (int?)c.Id, ct);

    public Task<bool> CardNoExistsAsync(string cardNo, CancellationToken ct = default) =>
        Cards.IgnoreQueryFilters().AnyAsync(c => c.CardNo == cardNo, ct);

    public void AddMembership(LibraryMembership card) => Cards.Add(card);

    public void RemoveMembership(LibraryMembership card) => Cards.Remove(card);
}
