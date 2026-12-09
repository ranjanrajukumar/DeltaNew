using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Safety;

/// <summary>A clinic visit row plus the student's name.</summary>
public sealed record ClinicVisitResponseDto(
    int Id, int StudentId, DateOnly VisitDate, string Complaint, string? Treatment, string? Medication, string Outcome, bool ParentInformed,
    string? StudentName) : AuditedRowDto;

/// <summary>An incident row plus the student's name (null when no student was involved).</summary>
public sealed record IncidentResponseDto(
    int Id, DateOnly IncidentDate, int? StudentId, string? Location, string Severity, string Description, string? ActionTaken, string Status,
    string? StudentName) : AuditedRowDto;

/// <summary>The Health &amp; Safety report: this month's clinic use, open incidents, and areas whose latest inspection needs action.</summary>
public sealed record HealthSummaryDto(
    int VisitsThisMonth, int SentHomeThisMonth, int OpenIncidents, int SeriousOpen,
    List<SafetyAreaActionDto> AreasNeedingAction, List<SafetyAreaOverdueDto> InspectionsOverdue);

/// <summary>An area whose latest inspection did not pass.</summary>
public sealed record SafetyAreaActionDto(int Id, string Area, string Result, DateOnly InspectionDate);

/// <summary>An area whose next inspection is overdue.</summary>
public sealed record SafetyAreaOverdueDto(int Id, string Area, DateOnly? NextDue);
