namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A subject's syllabus for the child's class with its completion.</summary>
public sealed record PortalSyllabusSubjectDto(
    int SubjectId, string SubjectName, int Total, int Completed, int Percent, List<PortalSyllabusTopicDto> Topics);
