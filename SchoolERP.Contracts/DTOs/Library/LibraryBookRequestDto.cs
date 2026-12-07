using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Library;

/// <summary>A book (POST and PUT /api/library/books).</summary>
public sealed record LibraryBookRequestDto(string? Title, string? Author, int? CategoryId, string? Isbn, int? Copies);
