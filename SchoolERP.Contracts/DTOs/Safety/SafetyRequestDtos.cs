namespace SchoolERP.Contracts.DTOs.Safety;

/// <summary>A clinic visit (create or partial update); outcome is e.g. returned_to_class or sent_home.</summary>
public sealed record ClinicVisitRequestDto(
    int? StudentId, DateOnly? VisitDate, string? Complaint, string? Treatment, string? Medication, string? Outcome, bool? ParentInformed);

/// <summary>An incident (create or partial update); severity minor|serious..., status open|closed...</summary>
public sealed record IncidentRequestDto(
    DateOnly? IncidentDate, int? StudentId, string? Location, string? Severity, string? Description, string? ActionTaken, string? Status);

/// <summary>A safety inspection (create or partial update); result pass or otherwise.</summary>
public sealed record SafetyInspectionRequestDto(
    DateOnly? InspectionDate, string? Area, string? Inspector, string? Result, string? Notes, DateOnly? NextDue);
