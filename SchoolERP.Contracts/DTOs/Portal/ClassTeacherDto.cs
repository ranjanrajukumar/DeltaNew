namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>The class teacher of a student's class and how to reach them.</summary>
public sealed record ClassTeacherDto(string Name, string? Designation, string? Phone, string? Email);
