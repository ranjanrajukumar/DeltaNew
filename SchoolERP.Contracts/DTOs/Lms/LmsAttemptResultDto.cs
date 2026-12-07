using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One question of an attempt: the answer given, the correct answer, whether it was right and the points awarded.</summary>
public sealed record LmsAttemptResultDto(
    string? Id, string Type, string? Prompt, JsonNode? Answer, double Points, JsonNode? CorrectAnswer, bool? Correct, double Awarded);
