namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>One quiz question: type single_choice|multiple_choice|true_false|short_answer with its choices and correct answer(s).</summary>
public sealed record LmsQuizQuestionRequestDto(
    string? Id, string? Type, string? Prompt, List<string?>? Choices, double? Points, double? CorrectIndex, List<double?>? CorrectIndexes,
    string? ExpectedAnswer);
