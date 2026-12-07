using SchoolERP.Contracts.DTOs.Common;

﻿namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>Allowed write fields for a class fee structure item.</summary>
public sealed record FeeStructureRequestDto(int? ClassId, string? Title, decimal? Amount, DateOnly? DueDate);
