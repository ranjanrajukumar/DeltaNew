namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A child linked to a parent profile.</summary>
public sealed record ParentChildDto(int StudentId, string Relation, string Name, string AdmissionNo, string? ClassName);
