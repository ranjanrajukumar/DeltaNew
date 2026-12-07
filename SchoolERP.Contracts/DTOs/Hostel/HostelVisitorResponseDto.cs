using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A visit row plus the boarder visited.</summary>
public sealed record HostelVisitorResponseDto(
    int Id,
    int StudentId,
    string VisitorName,
    string? Relation,
    string? Phone,
    string? Purpose,
    DateTime CheckIn,
    DateTime? CheckOut,
    string StudentName,
    string AdmissionNo) : AuditedRowDto;
