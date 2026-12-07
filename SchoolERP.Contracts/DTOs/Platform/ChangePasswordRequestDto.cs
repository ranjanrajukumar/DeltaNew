namespace SchoolERP.Contracts.DTOs.Platform;

public sealed record ChangePasswordRequestDto(string? CurrentPassword, string? NewPassword);
