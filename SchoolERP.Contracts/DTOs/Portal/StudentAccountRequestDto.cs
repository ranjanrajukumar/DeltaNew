namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>{ studentId, email?, password? }: a blank password uses the school default student password.</summary>
public sealed record StudentAccountRequestDto(int? StudentId, string? Email, string? Password);
