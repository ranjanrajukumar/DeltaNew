using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A question as the student sees it before answering (no correct answer).</summary>
public sealed record LmsQuizQuestionViewDto(string? Id, string Type, string? Prompt, JsonNode? Choices);
