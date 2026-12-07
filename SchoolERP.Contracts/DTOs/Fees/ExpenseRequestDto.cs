using SchoolERP.Contracts.DTOs.Common;

﻿namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>Allowed write fields for an expense.</summary>
public sealed record ExpenseRequestDto(string? Category, string? Description, decimal? Amount, DateOnly? SpentOn, string? Method, string? Reference);
