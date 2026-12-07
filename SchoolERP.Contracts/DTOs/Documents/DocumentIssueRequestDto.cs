namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>{ remarks?, conduct?, leavingDate?, leavingReason?, override? }: issuing a certificate (override = issue a TC despite dues).</summary>
public sealed record DocumentIssueRequestDto(string? Remarks, string? Conduct, string? LeavingDate, string? LeavingReason, bool? Override);
