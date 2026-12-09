namespace SchoolERP.Contracts.DTOs.Biometric;

/// <summary>POST /api/biometric/devices { name, serialNo, location? }.</summary>
public sealed record BiometricDeviceRequestDto(string? Name, string? SerialNo, string? Location);
