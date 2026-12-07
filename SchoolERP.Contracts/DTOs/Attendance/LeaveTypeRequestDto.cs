using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Attendance;

/// <summary>
/// { name, appliesTo, approver?, paid?, yearlyDays?, autoApproveDays?, active? }: create or replace a leave type.
/// The day counts are read as numbers (not whole numbers) so the service can answer 2.5 or -1 with its own message.
/// </summary>
public sealed record LeaveTypeRequestDto(
    string? Name, string? AppliesTo, string? Approver, bool? Paid, double? YearlyDays, double? AutoApproveDays, bool? Active);
