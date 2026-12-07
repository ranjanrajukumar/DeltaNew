namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>One slot of the hostel mess menu.</summary>
public sealed record PortalMealDto(int Id, string Day, string Meal, string Items);
