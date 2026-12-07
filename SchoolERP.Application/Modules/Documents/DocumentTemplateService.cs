using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Documents;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Documents;

/// <inheritdoc cref="IDocumentTemplateService"/>
public sealed partial class DocumentTemplateService(IDocumentRepository documents, ICurrentUser user, IUnitOfWork unitOfWork) : IDocumentTemplateService
{
    private const int MaxLength = 4000;
    public static readonly string[] Types = ["bonafide", "transfer", "character", "fee"];

    /// <summary>Values a template can use; which are filled depends on the certificate type.</summary>
    private static readonly (string Key, string Label)[] Placeholders =
    [
        ("school", "School name"), ("studentName", "Student name"), ("admissionNo", "Admission number"), ("className", "Class and section"),
        ("guardianName", "Parent / guardian"), ("dob", "Date of birth"), ("academicYear", "Academic year"), ("purpose", "Purpose given in the request"),
        ("child", "son / daughter / ward"), ("he", "He / She / The student"), ("his", "his / her / the"), ("conduct", "Conduct (character and transfer)"),
        ("leavingDate", "Leaving date (transfer)"), ("leavingReason", "Leaving reason (transfer)"), ("duesStatus", "cleared / not cleared (transfer)"),
        ("feesBilled", "Total fees billed (fee)"), ("feesPaid", "Total fees paid (fee)"), ("feesOutstanding", "Outstanding balance (fee)"),
    ];

    /// <summary>The built-in wording, as editable text. Blank lines separate paragraphs.</summary>
    private static readonly Dictionary<string, string> DefaultBody = new()
    {
        ["bonafide"] = "This is to certify that {{studentName}}, {{child}} of {{guardianName}}, bearing admission number {{admissionNo}} and born on {{dob}}, is a bonafide student of this school and is studying in Class {{className}} for the academic year {{academicYear}}.\n\nThis certificate is issued on request for the purpose of {{purpose}}.",
        ["character"] = "This is to certify that {{studentName}}, {{child}} of {{guardianName}}, admission number {{admissionNo}}, is a student of Class {{className}} of this school for the academic year {{academicYear}}.\n\n{{he}} bears a {{conduct}} moral character and conduct, to the best of our knowledge.",
        ["fee"] = "This is to certify that {{studentName}}, admission number {{admissionNo}}, of Class {{className}} for the academic year {{academicYear}}, has the following fee position with this school:\n\nTotal fees billed: {{feesBilled}}\nTotal fees paid: {{feesPaid}}\nOutstanding balance: {{feesOutstanding}}",
        ["transfer"] = "This is to certify that {{studentName}}, {{child}} of {{guardianName}}, admission number {{admissionNo}}, born on {{dob}}, was a student of Class {{className}} of this school.\n\n{{he}} left the school on {{leavingDate}} for the following reason: {{leavingReason}}.\n\n{{he}} has {{duesStatus}} all dues to the school, and {{his}} conduct was {{conduct}}. {{he}} is entitled to seek admission to another school.",
    };

    public static void CheckType(string? type)
    {
        if (!Types.Contains(type)) throw HttpException.BadRequest($"Type must be one of {string.Join(", ", Types)}");
    }

    public async Task<DocumentTemplatesDto> ListAsync(CancellationToken ct = default)
    {
        var rows = await documents.TemplatesAsync(ct);
        var placeholders = new JsonObject();
        foreach (var (key, label) in Placeholders) placeholders[key] = label;
        return new DocumentTemplatesDto(placeholders, Types.Select(type =>
        {
            var row = rows.FirstOrDefault(r => r.Type == type);
            return new DocumentTemplateDto(type, row is not null, row?.Body ?? DefaultBody[type], DefaultBody[type], row?.UpdatedByName, row is null ? null : row.Editondt ?? row.Addondt);
        }).ToList());
    }

    public async Task SaveAsync(string type, string? body, CancellationToken ct = default)
    {
        CheckType(type);
        var text = (body ?? "").Trim();
        if (text == "") throw HttpException.BadRequest("The wording cannot be empty");
        if (text.Length > MaxLength) throw HttpException.BadRequest($"The wording is limited to {MaxLength} characters");
        var unknown = PlaceholderUse().Matches(text).Select(m => m.Groups[1].Value).Distinct().Where(k => Placeholders.All(p => p.Key != k)).ToList();
        if (unknown.Count > 0) throw HttpException.BadRequest($"Unknown placeholder(s): {string.Join(", ", unknown.Select(k => "{{" + k + "}}"))}");
        var row = await documents.FindTemplateAsync(type, ct);
        if (row is null) documents.AddTemplate(new DocumentTemplate { Type = type, Body = text, UpdatedByName = user.Name });
        else
        {
            row.Body = text;
            row.UpdatedByName = user.Name;
        }
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ResetAsync(string type, CancellationToken ct = default)
    {
        CheckType(type);
        if (await documents.FindTemplateAsync(type, ct) is { } row)
        {
            documents.RemoveTemplate(row);
            await unitOfWork.SaveChangesAsync(ct);
        }
    }

    public async Task<string?> CustomBodyAsync(string type, CancellationToken ct = default) => (await documents.FindTemplateAsync(type, ct))?.Body;

    [GeneratedRegex(@"\{\{\s*(\w+)\s*\}\}")]
    private static partial Regex PlaceholderUse();
}
