namespace SchoolERP.Contracts.DTOs.Common;

/// <summary>
/// The seven audit columns every table row carries in a response (who/when added, edited, deleted, and the deleted flag),
/// as the Node app returned them with each row. Data only: response DTOs of whole rows inherit it so the JSON keeps its shape.
/// </summary>
public abstract record AuditedRowDto
{
    public string? Authadd { get; init; }
    public string? Authedit { get; init; }
    public string? Authdel { get; init; }
    public DateTime? Addondt { get; init; }
    public DateTime? Editondt { get; init; }
    public DateTime? Delondt { get; init; }
    public bool Delstatus { get; init; }
}
