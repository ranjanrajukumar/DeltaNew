using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>{ month }: YYYY-MM to generate draft payslips for.</summary>
public sealed record PayrollGenerateRequestDto(string? Month);
