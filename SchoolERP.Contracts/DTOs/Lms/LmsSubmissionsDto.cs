namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>An assignment and a row for every enrolled active student of the class, submitted or not.</summary>
public sealed record LmsSubmissionsDto(LmsSubmissionsAssignmentDto Assignment, List<LmsSubmissionRowDto> Rows);
