namespace SchoolERP.Contracts.DTOs.StudentLife;

/// <summary>POST /api/behavior { studentId, type, title, description?, date?, points? }: points is a size, the type gives the sign.</summary>
public sealed record BehaviorRequestDto(int? StudentId, string? Type, string? Title, string? Description, DateOnly? Date, double? Points);
