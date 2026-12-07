namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>An active student of the course's class and whether they are enrolled.</summary>
public sealed record LmsEnrollmentRowDto(int Id, string AdmissionNo, string Name, bool Enrolled);
