using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Library;

/// <summary>
/// A library card (POST and PUT /api/library/memberships). MaxBooks is text on purpose: the service treats "" as "use the
/// default limit" but a null as an invalid limit, and a numeric type would turn "" into null. MemberSince and ValidUntil are
/// text too so that a value that is no date gets the service's own "Member since / Valid until is not a valid date" message.
/// </summary>
public sealed record LibraryMembershipRequestDto(
    int? StudentId, string? MemberSince, string? ValidUntil, string? MaxBooks, string? Status, string? Notes);
