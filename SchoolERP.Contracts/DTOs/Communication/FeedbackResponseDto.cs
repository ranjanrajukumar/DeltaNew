namespace SchoolERP.Contracts.DTOs.Communication;

/// <summary>A feedback item or grievance as its reader may see it (an anonymous sender and the child are hidden from handlers).</summary>
public sealed record FeedbackResponseDto(
    int Id, string TicketNo, string Kind, string Category, string Subject, string Details, int? Rating, bool Anonymous, string SubmittedByName,
    string? SubmittedByRole, string? StudentName, string? ClassName, string Status, string Priority, int Level, string LevelLabel, bool CanAct,
    bool CanEscalate, string? Response, string? RespondedByName, DateTime? RespondedOn, DateTime? CreatedAt, List<FeedbackTimelineDto> Timeline);
