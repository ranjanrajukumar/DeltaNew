namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>Interview: { interviewDate, interviewTime (HH:mm), interviewPanel, interviewResult? }.</summary>
public sealed record AdmissionInterviewRequestDto(string? InterviewDate, string? InterviewTime, string? InterviewPanel, string? InterviewResult);
