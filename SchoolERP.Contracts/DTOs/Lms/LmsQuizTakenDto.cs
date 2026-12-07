namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>The result of a quiz attempt (written answers wait for review).</summary>
public sealed record LmsQuizTakenDto(int AttemptNo, double Score, double MaxScore, string ReviewStatus, DateTime CompletedAt);
