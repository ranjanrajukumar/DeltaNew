using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>Kept as text: the service tells '' (blank → required/default) from null and parses the number itself.
/// { basic, allowances = 0, deductions = 0 }: a staff member's salary terms.</summary>
public sealed record SalaryRequestDto(string? Basic, string? Allowances, string? Deductions);
