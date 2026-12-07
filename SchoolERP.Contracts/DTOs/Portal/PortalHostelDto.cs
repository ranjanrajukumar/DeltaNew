namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>Where a boarder lives, with the warden's contact (a day scholar gets { allocated: false } instead).</summary>
public sealed record PortalHostelDto(
    bool Allocated, string Hostel, string HostelType, string? WardenName, string? WardenPhone, string? Address, string Room, string? BedNo,
    string? MealPlan, DateOnly? StartDate, decimal MonthlyFee, decimal? SecurityDeposit, string? LocalGuardianName, string? LocalGuardianPhone,
    string? LocalGuardianRelation, bool ConsentReceived);
