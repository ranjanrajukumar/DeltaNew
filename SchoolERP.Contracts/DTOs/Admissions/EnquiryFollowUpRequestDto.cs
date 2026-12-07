namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>A contact and/or the next steps on an enquiry. Dates are YYYY-MM-DD text; '' clears one.</summary>
public sealed record EnquiryFollowUpRequestDto(string? FollowUpOn, string? VisitOn, string? FollowUpType, string? FollowUpNote, bool? Contacted, string? Note);
