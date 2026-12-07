using System.Text.Json;
using System.Text.Json.Serialization;
using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/exams/{id}/marks: records are [{ studentId, subjectId, marks }] or [{ studentId, subjectId, theory, practical }].</summary>
public sealed record ExamMarksRequestDto(List<ExamMarkItemDto?>? Records);

/// <summary>
/// One mark. Mark values are read as text: a number (or a number as text) is a mark, '' or null clears the entry, anything else is
/// refused with the range message. Theory and practical must also tell "not sent" (a mark given as one total) from "sent as null"
/// (a two-part mark left empty), so a null sent for them reads as ''.
/// </summary>
public sealed record ExamMarkItemDto
{
    public int? StudentId { get; init; }

    public int? SubjectId { get; init; }

    public string? Marks { get; init; }

    [JsonConverter(typeof(SentNullAsBlankConverter))]
    public string? Theory { get; init; }

    [JsonConverter(typeof(SentNullAsBlankConverter))]
    public string? Practical { get; init; }
}

/// <summary>A scalar read as text where a null that was sent becomes '' (told apart from a field that was not sent at all).</summary>
public sealed class SentNullAsBlankConverter : JsonConverter<string?>
{
    public override bool HandleNull => true;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => "",
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number => System.Text.Encoding.UTF8.GetString(reader.HasValueSequence ? System.Buffers.BuffersExtensions.ToArray(reader.ValueSequence) : reader.ValueSpan.ToArray()),
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        _ => throw new JsonException($"Unexpected {reader.TokenType}"),
    };

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else writer.WriteStringValue(value);
    }
}
