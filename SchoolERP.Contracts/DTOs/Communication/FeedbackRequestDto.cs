namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>{ kind: feedback|grievance, category, subject, details, rating? (1-5, feedback only), anonymous? }</summary>
public sealed record FeedbackRequestDto(string? Kind, string? Category, string? Subject, string? Details, double? Rating, bool? Anonymous);
