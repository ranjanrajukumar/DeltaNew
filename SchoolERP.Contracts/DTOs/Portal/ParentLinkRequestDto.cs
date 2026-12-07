namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>{ studentId, relation? }: links a child to a parent (relation defaults to Guardian).</summary>
public sealed record ParentLinkRequestDto(int? StudentId, string? Relation);
