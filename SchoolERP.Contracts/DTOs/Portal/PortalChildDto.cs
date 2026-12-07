namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A child the signed-in parent (or the student themself) may see.</summary>
public sealed record PortalChildDto(int Id, string Name, string AdmissionNo, string? ClassName, string Relation, bool HasPhoto);
