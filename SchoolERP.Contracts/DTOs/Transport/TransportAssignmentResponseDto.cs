namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>A rider: the student, their route and stop, and how they travel.</summary>
public sealed record TransportAssignmentResponseDto(
    int StudentId,
    string StudentName,
    string AdmissionNo,
    int RouteId,
    string RouteName,
    decimal MonthlyFee,
    int StopId,
    string StopName,
    string? PickupTime,
    DateOnly? StartDate,
    string TripType,
    string? AuthorizedPickupName,
    string? AuthorizedPickupPhone,
    string? Remarks);
