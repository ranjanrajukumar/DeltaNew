using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Library;

/// <summary>Allowed write fields for a library category.</summary>
public sealed record LibraryCategoryRequestDto(string? Name);
