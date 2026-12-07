namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>One menu entry: day mon..sun, meal breakfast|lunch|snacks|dinner; saving the same hostel/day/meal replaces it.</summary>
public sealed record HostelMealRequestDto(int? HostelId, string? Day, string? Meal, string? Items);
