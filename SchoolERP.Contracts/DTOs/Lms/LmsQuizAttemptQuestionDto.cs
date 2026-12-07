using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One question of an attempt for the teacher: the answer, the correct answer(s) (left out where the type has none) and the points.</summary>
public sealed record LmsQuizAttemptQuestionDto(
    string? Id, string Type, string? Prompt, double Points, JsonNode? Answer, JsonNode? Choices,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] JsonNode? CorrectIndex,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] JsonNode? CorrectIndexes,
    double Awarded);
