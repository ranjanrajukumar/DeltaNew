using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>
/// One quiz answer, which the client sends as whatever the question needs: a choice index (number or number as text), a list of
/// indexes (multiple choice), true/false, or written text. <see cref="Text"/> is the answer as JS String() would show it,
/// <see cref="Number"/> as JS Number() would read it (true = 1, false = 0, text that is not a number = null).
/// </summary>
[JsonConverter(typeof(LmsQuizAnswerConverter))]
public sealed record LmsQuizAnswerDto(string? Text, double? Number, bool? Flag, List<double?>? Choices);

/// <summary>Reads a <see cref="LmsQuizAnswerDto"/> from any JSON scalar or array.</summary>
public sealed class LmsQuizAnswerConverter : JsonConverter<LmsQuizAnswerDto?>
{
    private static double? Parse(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

    public override LmsQuizAnswerDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                var s = reader.GetString();
                return new LmsQuizAnswerDto(s, Parse(s), null, null);
            case JsonTokenType.Number:
                var raw = System.Text.Encoding.UTF8.GetString(reader.HasValueSequence ? System.Buffers.BuffersExtensions.ToArray(reader.ValueSequence) : reader.ValueSpan.ToArray());
                return new LmsQuizAnswerDto(raw, reader.GetDouble(), null, null);
            case JsonTokenType.True:
            case JsonTokenType.False:
                var flag = reader.TokenType == JsonTokenType.True;
                return new LmsQuizAnswerDto(flag ? "true" : "false", flag ? 1 : 0, flag, null);
            case JsonTokenType.StartArray:
                var list = new List<double?>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    list.Add(reader.TokenType switch
                    {
                        JsonTokenType.Number => reader.GetDouble(),
                        JsonTokenType.String => Parse(reader.GetString()),
                        JsonTokenType.True => 1,
                        JsonTokenType.False => 0,
                        _ => null,
                    });
                    if (reader.TokenType is JsonTokenType.StartArray or JsonTokenType.StartObject) reader.Skip();
                }
                return new LmsQuizAnswerDto(null, null, null, list);
            default:
                throw new JsonException($"Unexpected {reader.TokenType}");
        }
    }

    public override void Write(Utf8JsonWriter writer, LmsQuizAnswerDto? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else if (value.Choices is { } list)
        {
            writer.WriteStartArray();
            foreach (var n in list)
                if (n is { } d) writer.WriteNumberValue(d);
                else writer.WriteNullValue();
            writer.WriteEndArray();
        }
        else if (value.Flag is { } f) writer.WriteBooleanValue(f);
        else writer.WriteStringValue(value.Text);
    }
}
