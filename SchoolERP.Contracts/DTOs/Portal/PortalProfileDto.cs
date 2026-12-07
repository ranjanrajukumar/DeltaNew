namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Everything the student or their parents may read about the student, grouped in sections.</summary>
public sealed record PortalProfileDto(
    string Name, bool HasPhoto, ClassTeacherDto? ClassTeacher, List<PortalProfileSectionDto> Sections, object Qualifications, object Siblings);
