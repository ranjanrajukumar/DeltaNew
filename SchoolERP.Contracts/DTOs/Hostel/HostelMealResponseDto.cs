using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Hostel;

/// <summary>One mess menu entry.</summary>
public sealed record HostelMealResponseDto(int Id, int HostelId, string Day, string Meal, string Items) : AuditedRowDto;
