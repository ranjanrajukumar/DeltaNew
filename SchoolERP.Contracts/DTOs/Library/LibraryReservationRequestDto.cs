using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Library;

/// <summary>POST /api/library/reservations.</summary>
public sealed record LibraryReservationRequestDto(int? BookId, int? StudentId);
