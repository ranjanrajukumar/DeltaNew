namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>One staff ID card.</summary>
public sealed record StaffIdCardDto(
    int StaffId, string Name, string StaffNo, string? Designation, string? DepartmentName, string? Phone, string? Email, DateOnly? JoinDate, bool HasPhoto);
