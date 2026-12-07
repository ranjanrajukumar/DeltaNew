namespace SchoolERP.Contracts.DTOs.Students;

/// <summary>One row of a student's (or applicant's) qualifications; numbers sent for any column are read as text.</summary>
public sealed record QualificationRowDto(
    string? Exam, string? Board, string? Institute, string? Subject, string? Medium, string? EduStatus, string? Year, string? RollNo,
    string? MarksObtained, string? MaxMarks, string? Percent, string? Grade);
