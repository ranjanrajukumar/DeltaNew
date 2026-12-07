using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SchoolERP.Application.Common.Helpers;

/// <summary>
/// Lenient readers for the scalar types used in request bodies, the way Node read them: Number('5'), '' as null, String(5),
/// true/'true'/1, a date or a full timestamp. Anything that still cannot be read is a JsonException (400). Writing is the normal JSON form.
/// </summary>
public static class LenientConverters
{
    public static readonly JsonConverter[] All =
    [
        new Lenient<int?>(d => d == Math.Floor(d) && d is >= int.MinValue and <= int.MaxValue ? (int)d : throw new JsonException("Not a whole number")),
        new Lenient<long?>(d => d == Math.Floor(d) ? (long)d : throw new JsonException("Not a whole number")),
        new Lenient<double?>(d => d),
        new LenientDecimal(),
        new LenientBool(),
        new LenientDate(),
        new LenientString(),
    ];

    /// <summary>The raw text of a number, string or boolean token; null for null; '' stays ''.</summary>
    private static string? Text(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.Null => null,
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number => System.Text.Encoding.UTF8.GetString(reader.HasValueSequence ? System.Buffers.BuffersExtensions.ToArray(reader.ValueSequence) : reader.ValueSpan.ToArray()),
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        _ => throw new JsonException($"Unexpected {reader.TokenType}"),
    };

    private sealed class Lenient<T>(Func<double, T> from) : JsonConverter<T>
    {
        public override bool HandleNull => true;

        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType is JsonTokenType.True) return from(1);
            if (reader.TokenType is JsonTokenType.False) return from(0);
            var s = Text(ref reader)?.Trim();
            if (string.IsNullOrEmpty(s)) return default;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d)
                ? from(d)
                : throw new JsonException($"'{s}' is not a number");
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            if (value is null) writer.WriteNullValue();
            else JsonSerializer.Serialize(writer, value);
        }
    }

    private sealed class LenientDecimal : JsonConverter<decimal?>
    {
        public override bool HandleNull => true;

        public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType is JsonTokenType.True) return 1;
            if (reader.TokenType is JsonTokenType.False) return 0;
            var s = Text(ref reader)?.Trim();
            if (string.IsNullOrEmpty(s)) return null;
            return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : throw new JsonException($"'{s}' is not a number");
        }

        public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
        {
            if (value is { } d) writer.WriteNumberValue(d); else writer.WriteNullValue();
        }
    }

    /// <summary>true/false, 1/0, 'true'/'false', '1'/'0'; '' is null.</summary>
    private sealed class LenientBool : JsonConverter<bool?>
    {
        public override bool HandleNull => true;

        public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var s = Text(ref reader)?.Trim();
            if (string.IsNullOrEmpty(s)) return null;
            return s.ToLowerInvariant() switch
            {
                "true" or "1" => true,
                "false" or "0" => false,
                _ => throw new JsonException($"'{s}' is not true or false"),
            };
        }

        public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
        {
            if (value is { } b) writer.WriteBooleanValue(b); else writer.WriteNullValue();
        }
    }

    /// <summary>YYYY-MM-DD or a full timestamp; '' is null.</summary>
    private sealed class LenientDate : JsonConverter<DateOnly?>
    {
        public override bool HandleNull => true;

        public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var s = Text(ref reader)?.Trim();
            if (string.IsNullOrEmpty(s)) return null;
            return Body.AsDate(JsonValue.Create(s)) ?? throw new JsonException($"'{s}' is not a date");
        }

        public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options)
        {
            if (value is { } d) writer.WriteStringValue(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)); else writer.WriteNullValue();
        }
    }

    /// <summary>String(value): numbers and booleans sent where text is expected (a phone number typed as a number) become text.</summary>
    private sealed class LenientString : JsonConverter<string?>
    {
        public override bool HandleNull => true;

        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Text(ref reader);

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            if (value is null) writer.WriteNullValue(); else writer.WriteStringValue(value);
        }
    }
}
