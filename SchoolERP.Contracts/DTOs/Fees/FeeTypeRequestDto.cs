using SchoolERP.Contracts.DTOs.Common;

﻿namespace SchoolERP.Contracts.DTOs.Fees;

/// <summary>Allowed write fields for a fee type.</summary>
public sealed record FeeTypeRequestDto(string? Name, string? Description);
