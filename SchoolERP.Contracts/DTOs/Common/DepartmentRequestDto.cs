namespace SchoolERP.Contracts.DTOs.Common;

/// <summary>Allowed write fields for a department.</summary>
public sealed record DepartmentRequestDto(string? Name, int? HeadStaffId);
