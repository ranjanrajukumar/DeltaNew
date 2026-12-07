namespace SchoolERP.Contracts.DTOs.Students;

/// <summary>One sibling row: relation, their admission no. (or a parent's employee code), name and class.</summary>
public sealed record SiblingRowDto(string? Type, string? AdmissionNo, string? Name, string? ClassName);
