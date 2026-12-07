namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>One student ID card.</summary>
public sealed record StudentIdCardDto(
    int StudentId, string Name, string AdmissionNo, string? RollNo, string? ClassName, DateOnly? Dob, string? GuardianName, string? GuardianPhone, bool HasPhoto);
