namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>An assignment: title, instructions, due date (YYYY-MM-DD), maximum score (1 to 10000) and visibility.</summary>
public sealed record LmsAssignmentRequestDto(string? Title, string? Instructions, string? DueOn, double? MaxScore, bool? Published);
