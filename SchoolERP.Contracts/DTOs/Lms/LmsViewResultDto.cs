namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>{ ok, viewCount } after a lesson view is recorded.</summary>
public sealed record LmsViewResultDto(bool Ok, int ViewCount);
