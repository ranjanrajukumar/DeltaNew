using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>
/// POST /api/exams/assign: groupId null/0 detaches the exam. Weight is read as text: not sent or '' leaves the weight as it is;
/// anything else, including a null that was sent, must be a whole number from 1 to 1000 (as in Node, where a null weight is refused).
/// </summary>
public sealed record ExamAssignmentRequestDto(int? ExamId, int? GroupId, [property: JsonConverter(typeof(SentNullAsTextConverter))] string? Weight);

/// <summary>A scalar read as text where a null that was sent becomes the text "null", so it is checked (and refused) rather than skipped.</summary>
public sealed class SentNullAsTextConverter : JsonConverter<string?>
{
    public override bool HandleNull => true;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => "null",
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
