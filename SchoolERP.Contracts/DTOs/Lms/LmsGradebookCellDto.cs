namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One assignment of a gradebook row (score as the stored decimal text).</summary>
public sealed record LmsGradebookCellDto(bool Submitted, string? Score, string? Feedback);
