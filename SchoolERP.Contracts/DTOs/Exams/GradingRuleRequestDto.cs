using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>PUT /api/exams/grading: a new version of a board's grading rule (board is its id or name; CBSE when not sent).</summary>
public sealed record GradingRuleRequestDto(string? Board, decimal? PassPercent, List<GradeBandDto>? Bands, string? SourceRef, string? ChangeNote);
