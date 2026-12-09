using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Type-ahead searches for pickers (the Node app's lookup/lookup.routes.js and middleware/typeahead.js; EF Core, read-only).</summary>
public interface ILookupRepository
{
    Task<List<Student>> StudentsAsync(TypeaheadQuery query, string? status, string? classId, CancellationToken ct = default);

    Task<List<Staff>> StaffAsync(TypeaheadQuery query, string? status, string? departmentId, CancellationToken ct = default);

    Task<List<Book>> BooksAsync(TypeaheadQuery query, CancellationToken ct = default);

    Task<List<Parent>> ParentsAsync(TypeaheadQuery query, CancellationToken ct = default);
}

/// <summary>
/// One type-ahead request: every term must match at least one searched field (LIKE %term%); <see cref="Id"/> asks for that one
/// record instead; <see cref="Exclude"/> leaves records out (not with <see cref="Id"/>).
/// </summary>
public sealed record TypeaheadQuery(IReadOnlyList<string> Terms, int Limit, int? Id, IReadOnlyList<int> Exclude);
