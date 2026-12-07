namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A student's written answer and/or link to their work.</summary>
public sealed record LmsSubmitRequestDto(string? Response, string? ResourceUrl);
