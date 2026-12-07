namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A student login with the student it belongs to.</summary>
public sealed record StudentAccountResponseDto(
    int Id, int StudentId, string Email, string StudentName, string AdmissionNo, string? ClassName, string StudentStatus);
