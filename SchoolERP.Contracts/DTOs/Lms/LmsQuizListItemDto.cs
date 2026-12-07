using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A quiz in the staff list, with its questions (and answers) and how many attempts it has.</summary>
public sealed record LmsQuizListItemDto(
    int Id, string Title, string? Description, JsonNode? Questions, DateOnly? DueOn, int MaxAttempts, bool Published, int AttemptCount);
