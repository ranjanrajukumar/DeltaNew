namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>A student and how many activities they attended.</summary>
public sealed record ActiveStudentDto(int StudentId, string Name, string AdmissionNo, int Count);
