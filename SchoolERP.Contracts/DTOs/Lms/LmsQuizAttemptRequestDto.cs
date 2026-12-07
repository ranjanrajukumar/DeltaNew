namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A quiz attempt: { answers: { questionId: choice index | [indexes] | true/false | text } }; each answer is checked by its question type.</summary>
public sealed record LmsQuizAttemptRequestDto(Dictionary<string, LmsQuizAnswerDto?>? Answers);
