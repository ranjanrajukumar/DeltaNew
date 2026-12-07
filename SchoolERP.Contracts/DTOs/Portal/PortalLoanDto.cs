namespace SchoolERP.Contracts.DTOs.Portal;

/// <summary>A book the child borrowed.</summary>
public sealed record PortalLoanDto(int Id, string Title, string? Author, DateOnly IssuedOn, DateOnly DueOn, DateOnly? ReturnedOn, decimal Fine, bool Overdue);
