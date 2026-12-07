using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Library;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Library;

/// <summary>
/// The library (the Node app's library.service.js, libraryExtras.service.js and membership.service.js): books and copies, loans
/// with late fines billed as fees, the reservation queue, categories, library cards, borrowers and the summary.
/// </summary>
public sealed class LibraryService(
    ILibraryRepository library, IStudentRepository students, IFeeBilling billing, ISettingsReader settings, IUnitOfWork unitOfWork) : ILibraryService
{
    private static readonly string[] BookFields = ["title", "author", "categoryId", "isbn"];
    private const int MaxLoanDays = 90;

    private static long Cents(decimal v) => (long)Math.Floor(v * 100 + 0.5m);
    private static long Cents(double v) => (long)Math.Floor(v * 100 + 0.5);

    // ---------------------------------------------------------------- books

    public async Task<List<JsonObject>> BooksAsync(CancellationToken ct = default) =>
        (await library.BooksWithCategoryAsync(ct)).Select(b =>
        {
            var category = b.LibraryCategory;
            b.LibraryCategory = null;
            var json = JsonDefaults.ToJsonObject(b);
            json["LibraryCategory"] = category is null ? null : new JsonObject { ["name"] = category.Name };
            return json;
        }).ToList();

    /// <summary>The copy count sent: '' or null counts as 0 (Number(null)); text that is no number is refused when the body is read.</summary>
    private static int CopiesOf(LibraryBookRequestDto request) => request.Copies ?? 0;

    public async Task<int> CreateBookAsync(LibraryBookRequestDto request, CancellationToken ct = default)
    {
        if ((request.Title ?? "").Trim() == "") throw HttpException.BadRequest("Title is required");
        var copies = request.Copies is not null ? CopiesOf(request) : 1;
        var book = new Book { Copies = copies, Available = copies };
        CrudService.Apply(request, BookFields, book);
        library.Add(book);
        await unitOfWork.SaveChangesAsync(ct);
        return book.Id;
    }

    /// <summary>Changing the copy count shifts availability by the same amount, but never below what is on loan.</summary>
    public async Task UpdateBookAsync(int id, LibraryBookRequestDto request, CancellationToken ct = default)
    {
        var book = await library.FindAsync(id, ct) ?? throw HttpException.NotFound("Book not found");
        if (request.Copies is not null)
        {
            var copies = CopiesOf(request);
            var onLoan = book.Copies - book.Available;
            if (copies < onLoan) throw HttpException.Conflict($"{onLoan} copies are on loan, so copies cannot go below that");
            book.Copies = copies;
            book.Available = copies - onLoan;
        }
        CrudService.Apply(request, BookFields, book);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteBookAsync(int id, CancellationToken ct = default)
    {
        var book = await library.FindAsync(id, ct) ?? throw HttpException.NotFound("Book not found");
        if (book.Available < book.Copies) throw HttpException.Conflict("This book has copies on loan");
        library.Remove(book);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- loans

    public async Task<List<object>> IssuesAsync(bool open, CancellationToken ct = default)
    {
        var today = Clock.Today();
        return (await library.IssuesAsync(open, ct)).Select(i => (object)new
        {
            id = i.Id,
            bookId = i.BookId,
            studentId = i.StudentId,
            bookTitle = i.Book!.Title,
            studentName = $"{i.Student!.FirstName} {i.Student.LastName}",
            admissionNo = i.Student.AdmissionNo,
            issuedOn = i.IssuedOn,
            dueOn = i.DueOn,
            returnedOn = i.ReturnedOn,
            fine = i.Fine,
            overdue = i.ReturnedOn is null && i.DueOn < today,
        }).ToList();
    }

    /// <summary>Number(text) for a field kept as text: null when blank or not a number.</summary>
    private static double? NumberOf(string? text) => text is null ? null : Body.AsNumber(JsonValue.Create(text));

    public async Task<int> IssueAsync(LibraryIssueRequestDto request, CancellationToken ct = default)
    {
        // missing or '' : the default loan period; null or text that is no number : refused
        var days = request.Days is null || request.Days == ""
            ? await settings.GetNumberAsync("library.loanDays", ct)
            : NumberOf(request.Days) ?? double.NaN;
        if (days != Math.Floor(days) || days < 1 || days > MaxLoanDays) throw HttpException.BadRequest($"Loan period must be 1 to {MaxLoanDays} days");

        return await unitOfWork.InTransactionAsync(async () =>
        {
            var book = (request.BookId is { } bookId ? await library.LockBookAsync(bookId, ct) : null) ?? throw HttpException.NotFound("Book not found");
            var studentId = request.StudentId ?? 0;
            var student = await students.GetAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
            if (student.Status != "active") throw HttpException.Conflict("Only active students can borrow books");
            if (book.Available < 1) throw HttpException.Conflict("No copies are available");
            await CheckMembershipAsync(studentId, ct);
            await ClaimForIssueAsync(book, studentId, ct);

            var issuedOn = Clock.Today();
            var issue = new BookIssue { BookId = book.Id, StudentId = studentId, IssuedOn = issuedOn, DueOn = issuedOn.AddDays((int)days) };
            library.AddIssue(issue);
            book.Available -= 1;
            await unitOfWork.SaveChangesAsync(ct);
            return issue.Id;
        }, ct);
    }

    /// <summary>One fee per loan; billing skips a title the student already has, so a fine is never billed twice.</summary>
    private static string FineTitle(int issueId, string bookTitle)
    {
        var title = $"Library fine #{issueId}: {bookTitle}";
        return title.Length > 120 ? title[..120] : title;
    }

    /// <summary>
    /// Closes a loan, charging the fine per day (Settings) for each day past the due date. The fine is billed to the student as
    /// a normal fee in the same transaction as the return.
    /// </summary>
    public Task<object> ReturnAsync(int issueId, CancellationToken ct = default) => unitOfWork.InTransactionAsync<object>(async () =>
    {
        var issue = await library.LockIssueAsync(issueId, ct) ?? throw HttpException.NotFound("Issue not found");
        if (issue.ReturnedOn is not null) throw HttpException.Conflict("This book was already returned");

        var returnedOn = Clock.Today();
        var lateDays = Math.Max(returnedOn.DayNumber - issue.DueOn.DayNumber, 0);
        var fine = Cents(await settings.GetNumberAsync("library.finePerDay", ct)) * lateDays / 100m;

        var book = await library.LockBookAsync(issue.BookId, ct) ?? throw HttpException.NotFound("Book not found");
        book.Available += 1;
        issue.ReturnedOn = returnedOn;
        issue.Fine = fine;
        await unitOfWork.SaveChangesAsync(ct);
        if (fine > 0) await billing.BillStudentsAsync([issue.StudentId], FineTitle(issue.Id, book.Title), fine, returnedOn, ct);
        return new { fine, lateDays, billed = fine > 0 };
    }, ct);

    /// <summary>Bills fines from loans returned before fines were billed automatically. Safe to repeat.</summary>
    public async Task<object> BillPastFinesAsync(CancellationToken ct = default)
    {
        var issues = await library.FinedReturnsAsync(ct);
        int created = 0, skipped = 0;
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var i in issues)
            {
                var (c, s) = await billing.BillStudentsAsync([i.StudentId], FineTitle(i.Id, i.Book!.Title), i.Fine, i.ReturnedOn, ct);
                created += c;
                skipped += s;
            }
            return true;
        }, ct);
        return new { created, skipped };
    }

    // ---------------------------------------------------------------- reservations

    public async Task<List<object>> ReservationsAsync(string? status, CancellationToken ct = default)
    {
        var position = new Dictionary<int, int>();
        var rows = (await library.ReservationsAsync(string.IsNullOrEmpty(status) ? null : status, ct)).Select(r =>
        {
            int? place = r.Status == "active" ? position.GetValueOrDefault(r.BookId) + 1 : null;
            if (place is { } p) position[r.BookId] = p;
            return (object)new
            {
                id = r.Id,
                bookId = r.BookId,
                studentId = r.StudentId,
                bookTitle = r.Book!.Title,
                available = r.Book.Available,
                studentName = $"{r.Student!.FirstName} {r.Student.LastName}",
                admissionNo = r.Student.AdmissionNo,
                reservedOn = r.ReservedOn,
                status = r.Status,
                queuePosition = place,
            };
        }).ToList();
        rows.Reverse();
        return rows;
    }

    /// <summary>Only a book with no free copy can be reserved; one reservation per student per book at a time.</summary>
    public async Task<int> ReserveAsync(LibraryReservationRequestDto request, CancellationToken ct = default)
    {
        var book = (request.BookId is { } bookId ? await library.GetAsync(bookId, ct) : null) ?? throw HttpException.NotFound("Book not found");
        var studentId = request.StudentId ?? 0;
        var student = await students.GetAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
        if (student.Status != "active") throw HttpException.Conflict("Only active students can reserve books");
        if (book.Available > 0) throw HttpException.Conflict("Copies are available, so issue the book instead of reserving it");
        if (await library.HasActiveReservationAsync(book.Id, studentId, ct)) throw HttpException.Conflict("This student already has a reservation for this book");
        if (await library.HasOpenIssueAsync(book.Id, studentId, ct)) throw HttpException.Conflict("This student already has this book");
        var reservation = new BookReservation { BookId = book.Id, StudentId = studentId, ReservedOn = Clock.Today() };
        library.AddReservation(reservation);
        await unitOfWork.SaveChangesAsync(ct);
        return reservation.Id;
    }

    public async Task CancelReservationAsync(int id, CancellationToken ct = default)
    {
        var reservation = await library.FindReservationAsync(id, ct) ?? throw HttpException.NotFound("Reservation not found");
        if (reservation.Status != "active") throw HttpException.Conflict("Only an active reservation can be cancelled");
        reservation.Status = "cancelled";
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Inside the issue transaction: copies free right now are first promised to earlier reservations, so a student who is not
    /// at the front of the queue cannot take the returned copy. The student's own reservation is fulfilled.
    /// </summary>
    private async Task ClaimForIssueAsync(Book book, int studentId, CancellationToken ct)
    {
        var queue = await library.QueueAsync(book.Id, ct);
        var own = queue.FirstOrDefault(r => r.StudentId == studentId);
        var ahead = own is null ? queue.Count : queue.IndexOf(own);
        if (book.Available <= ahead) throw HttpException.Conflict("The free copies are held for students who reserved this book first");
        if (own is not null) own.Status = "fulfilled";
    }

    // ---------------------------------------------------------------- categories

    public async Task<List<object>> CategoriesAsync(CancellationToken ct = default) =>
        (await library.CategoriesWithBooksAsync(ct)).Select(c => (object)new { id = c.Id, name = c.Name, bookCount = c.Books.Count }).ToList();

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var category = await library.FindCategoryAsync(id, ct) ?? throw HttpException.NotFound("Category not found");
        if (await library.CategoryHasBooksAsync(id, ct)) throw HttpException.Conflict("Books still use this category");
        library.RemoveCategory(category);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- library cards

    /// <summary>Cards with what each holder has out now and has been fined, expired cards flagged.</summary>
    public async Task<List<object>> MembershipsAsync(CancellationToken ct = default)
    {
        var cards = await library.MembershipsAsync(ct);
        var issues = await library.AllIssuesAsync(ct);
        var today = Clock.Today();
        return cards.Select(c =>
        {
            var mine = issues.Where(i => i.StudentId == c.StudentId).ToList();
            var outNow = mine.Where(i => i.ReturnedOn is null).ToList();
            return (object)new
            {
                id = c.Id,
                studentId = c.StudentId,
                cardNo = c.CardNo,
                studentName = $"{c.Student!.FirstName} {c.Student.LastName}",
                admissionNo = c.Student.AdmissionNo,
                studentStatus = c.Student.Status,
                memberSince = c.MemberSince,
                validUntil = c.ValidUntil,
                maxBooks = c.MaxBooks,
                status = c.Status,
                notes = c.Notes,
                expired = c.ValidUntil is { } v && v < today,
                onLoan = outNow.Count,
                overdue = outNow.Count(i => i.DueOn < today),
                borrowed = mine.Count,
                fines = mine.Sum(i => Cents(i.Fine)) / 100m,
            };
        }).ToList();
    }

    /// <summary>A date kept as text: null when not sent or ''; a 400 naming the field when it is no date.</summary>
    private static DateOnly? CheckedDate(string? text, string label) =>
        string.IsNullOrEmpty(text) ? null : Body.AsDate(JsonValue.Create(text)) ?? throw HttpException.BadRequest($"{label} is not a valid date");

    /// <summary>maxBooks was sent and is not '' (a sent null still counts, and is refused by CheckFields).</summary>
    private static bool MaxBooksSent(LibraryMembershipRequestDto r) => r.MaxBooks is not null && r.MaxBooks != "";

    private static void CheckFields(LibraryMembershipRequestDto r)
    {
        var since = CheckedDate(r.MemberSince, "Member since");
        var until = CheckedDate(r.ValidUntil, "Valid until");
        if (since is not null && until is not null && until < since) throw HttpException.BadRequest("The card cannot expire before it starts");
        if (MaxBooksSent(r) && !(NumberOf(r.MaxBooks) is { } n && n == Math.Floor(n) && n >= 1 && n <= 50))
            throw HttpException.BadRequest("Book limit must be a whole number from 1 to 50");
        if (!string.IsNullOrEmpty(r.Status) && r.Status is not ("active" or "suspended")) throw HttpException.BadRequest("Status is invalid");
    }

    private static string? Notes(LibraryMembershipRequestDto r) =>
        string.IsNullOrEmpty(r.Notes) ? null : r.Notes.Length > 255 ? r.Notes[..255] : r.Notes;

    public async Task<int> CreateMembershipAsync(LibraryMembershipRequestDto r, CancellationToken ct = default)
    {
        CheckFields(r);
        var holder = (r.StudentId is { } sid ? await students.GetAsync(sid, ct) : null) ?? throw HttpException.NotFound("Student not found");
        if (holder.Status != "active") throw HttpException.Conflict("Only active students can have a library card");
        if (await library.MembershipOfStudentAsync(holder.Id, ct) is not null) throw HttpException.Conflict("This student already has a library card");
        var limit = !MaxBooksSent(r)
            ? (int)await settings.GetNumberAsync("library.defaultMaxBooks", ct)
            : (int)NumberOf(r.MaxBooks)!.Value;
        var card = new LibraryMembership
        {
            StudentId = holder.Id,
            CardNo = await Numbering.NextAsync(
                await settings.GetStringAsync("numbering.library", ct),
                async () => await library.MaxMembershipIdAsync(ct),
                async candidate => await library.CardNoExistsAsync(candidate, ct)),
            MemberSince = CheckedDate(r.MemberSince, "Member since") ?? Clock.Today(),
            ValidUntil = CheckedDate(r.ValidUntil, "Valid until"),
            MaxBooks = limit,
            Status = string.IsNullOrEmpty(r.Status) ? "active" : r.Status,
            Notes = Notes(r),
        };
        library.AddMembership(card);
        await unitOfWork.SaveChangesAsync(ct);
        return card.Id;
    }

    public async Task UpdateMembershipAsync(int id, LibraryMembershipRequestDto r, CancellationToken ct = default)
    {
        CheckFields(r);
        var card = await library.FindMembershipAsync(id, ct) ?? throw HttpException.NotFound("Library card not found");
        if (CheckedDate(r.MemberSince, "Member since") is { } since) card.MemberSince = since;
        if (r.ValidUntil is not null) card.ValidUntil = CheckedDate(r.ValidUntil, "Valid until");
        if (MaxBooksSent(r)) card.MaxBooks = (int)NumberOf(r.MaxBooks)!.Value;
        if (!string.IsNullOrEmpty(r.Status)) card.Status = r.Status;
        if (r.Notes is not null) card.Notes = Notes(r);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteMembershipAsync(int id, CancellationToken ct = default)
    {
        var card = await library.FindMembershipAsync(id, ct) ?? throw HttpException.NotFound("Library card not found");
        if (await library.OpenIssueCountAsync(card.StudentId, ct) > 0) throw HttpException.Conflict("This student still has books out; get them back first");
        library.RemoveMembership(card);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Inside the issue transaction: a student with a card must hold an active, unexpired one and be under its limit; one without
    /// a card may borrow unless Settings → Library requires membership.
    /// </summary>
    private async Task CheckMembershipAsync(int studentId, CancellationToken ct)
    {
        var card = await library.MembershipOfStudentAsync(studentId, ct);
        if (card is null)
        {
            if (await settings.GetFlagAsync("library.requireMembership", ct)) throw HttpException.Conflict("This student needs a library card before borrowing");
            return;
        }
        if (card.Status != "active") throw HttpException.Conflict($"Library card {card.CardNo} is suspended");
        if (card.ValidUntil is { } until && until < Clock.Today()) throw HttpException.Conflict($"Library card {card.CardNo} expired on {until:yyyy-MM-dd}");
        var outNow = await library.OpenIssueCountAsync(studentId, ct);
        if (outNow >= card.MaxBooks)
            throw HttpException.Conflict($"Library card {card.CardNo} allows {card.MaxBooks} book(s) at a time and {outNow} are already out");
    }

    // ---------------------------------------------------------------- members and summary

    /// <summary>Every student who has ever borrowed, with what they hold now and what they have been fined.</summary>
    public async Task<List<object>> MembersAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        return (await library.IssuesWithStudentAsync(ct))
            .GroupBy(i => i.StudentId)
            .Select(g =>
            {
                var s = g.First().Student!;
                return new
                {
                    studentId = g.Key,
                    studentName = $"{s.FirstName} {s.LastName}",
                    admissionNo = s.AdmissionNo,
                    status = s.Status,
                    borrowed = g.Count(),
                    onLoan = g.Count(i => i.ReturnedOn is null),
                    overdue = g.Count(i => i.ReturnedOn is null && i.DueOn < today),
                    fines = g.Sum(i => Cents(i.Fine)) / 100m,
                };
            })
            .OrderByDescending(m => m.onLoan).ThenByDescending(m => m.borrowed)
            .Select(m => (object)m)
            .ToList();
    }

    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        var books = await library.BooksWithCategoryAsync(ct);
        var issues = await library.AllIssuesAsync(ct);
        var outNow = issues.Where(i => i.ReturnedOn is null).ToList();
        return new
        {
            titles = books.Count,
            copies = books.Sum(b => b.Copies),
            onLoan = outNow.Count,
            overdue = outNow.Count(i => i.DueOn < today),
            activeReservations = await library.ActiveReservationCountAsync(ct),
            finesCharged = issues.Sum(i => Cents(i.Fine)) / 100m,
            mostBorrowed = (await library.MostBorrowedAsync(ct)).Select(p => new { title = p.Title, loans = p.Loans }),
            byCategory = (await library.CategoriesWithBooksAsync(ct)).Select(c => new { name = c.Name, titles = c.Books.Count, copies = c.Books.Sum(b => b.Copies) }),
        };
    }
}
