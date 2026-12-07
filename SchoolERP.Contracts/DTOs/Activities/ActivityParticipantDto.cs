namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>A registered student with attendance, consent and result.</summary>
public sealed record ActivityParticipantDto(
    int StudentId, string Name, string AdmissionNo, string? ClassName, string Status, string Consent, string? Result, string? Remarks);
