using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.HR;

/// <summary>A staff record (create or partial update): the core fields plus every detail in StaffService.Details.</summary>
public sealed record StaffRequestDto(
    string? StaffNo,
    string? FirstName,
    string? LastName,
    string? Designation,
    int? DepartmentId,
    string? Phone,
    string? Email,
    DateOnly? JoinDate,
    string? Status,
    string? StaffCategory,
    string? MiddleName,
    string? Gender,
    DateOnly? Dob,
    string? MaritalStatus,
    string? BloodGroup,
    string? NationalId,
    string? PanNo,
    string? Address,
    string? City,
    string? State,
    string? Pincode,
    string? Qualification,
    decimal? ExperienceYears,
    string? EmploymentType,
    string? PreviousEmployer,
    string? EmergencyName,
    string? EmergencyPhone,
    string? BankName,
    string? BankAccountNo,
    string? Ifsc,
    string? Remarks);
