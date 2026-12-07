namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>{ studentId, type: bonafide|transfer|character|fee, purpose? }: a certificate request.</summary>
public sealed record DocumentRequestDto(int? StudentId, string? Type, string? Purpose);
