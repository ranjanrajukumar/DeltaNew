namespace SchoolERP.Contracts.DTOs.Activities;

/// <summary>A recorded result (achievement).</summary>
public sealed record ActivityAchievementDto(string StudentName, string AdmissionNo, string Activity, string? KindLabel, DateOnly Date, string Result);
