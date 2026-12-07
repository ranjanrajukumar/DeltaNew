using SchoolERP.Contracts.DTOs.Common;

﻿namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>Allowed write fields for income other than fees.</summary>
public sealed record IncomeRequestDto(string? Source, string? Description, decimal? Amount, DateOnly? ReceivedOn, string? Method, string? Reference);
