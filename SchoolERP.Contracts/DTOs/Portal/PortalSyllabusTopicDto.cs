namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>One syllabus topic and how far it has been taught.</summary>
public sealed record PortalSyllabusTopicDto(
    int Id, int Sequence, string Title, string? Objective, string Status, DateOnly? PlannedDate, DateOnly? CompletedOn);
