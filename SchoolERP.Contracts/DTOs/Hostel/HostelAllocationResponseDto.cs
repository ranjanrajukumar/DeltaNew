namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>A boarder: the student, their room and hostel, and the boarding details.</summary>
public sealed record HostelAllocationResponseDto(
    int StudentId,
    string StudentName,
    string AdmissionNo,
    int RoomId,
    string RoomNo,
    int HostelId,
    string HostelName,
    decimal MonthlyFee,
    DateOnly? StartDate,
    string? BedNo,
    string? MealPlan,
    string? LocalGuardianName,
    string? LocalGuardianPhone,
    string? LocalGuardianRelation,
    decimal? SecurityDeposit,
    bool ConsentReceived,
    string? Remarks);
