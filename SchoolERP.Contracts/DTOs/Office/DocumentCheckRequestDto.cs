namespace SchoolERP.Contracts.DTOs.Office;

/// <summary>PUT /api/document-checks { studentId, title, status, note }.</summary>
public sealed record DocumentCheckRequestDto(int? StudentId, string? Title, string? Status, string? Note);
