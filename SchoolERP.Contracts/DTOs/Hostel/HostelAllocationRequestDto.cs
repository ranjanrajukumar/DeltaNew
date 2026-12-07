namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>
/// Puts a student in a room (or moves them) with the boarding details. securityDeposit stays text so '' means none, as in Node;
/// mealPlan is veg, non_veg, jain or other.
/// </summary>
public sealed record HostelAllocationRequestDto(
    int? StudentId,
    int? RoomId,
    DateOnly? StartDate,
    string? BedNo,
    string? MealPlan,
    string? LocalGuardianName,
    string? LocalGuardianPhone,
    string? LocalGuardianRelation,
    string? SecurityDeposit,
    bool? ConsentReceived,
    string? Remarks);
