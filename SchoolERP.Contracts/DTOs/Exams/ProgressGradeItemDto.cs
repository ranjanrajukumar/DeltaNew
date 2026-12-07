namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>One co-scholastic grade: a student's grade (and optional remark) in one area.</summary>
public sealed record ProgressGradeItemDto(int? StudentId, int? AreaId, string? Grade, string? Remark);
