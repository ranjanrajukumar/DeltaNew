using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Helpers;

namespace SchoolERP.Application.Modules.Reports.Designer;

/// <summary>
/// The JavaScript value rules the Node report engine relied on. A report value is null (undefined), a string, a double or a bool;
/// rows hold strings and doubles ('' for an empty value).
/// </summary>
internal static class JsValues
{
    /// <summary>Number(v): NaN when it is not a number.</summary>
    public static double ToNumber(object? v) => v switch
    {
        null => double.NaN,
        double d => d,
        int i => i,
        long l => l,
        decimal m => (double)m,
        bool b => b ? 1 : 0,
        string s => StringToNumber(s),
        _ => double.NaN,
    };

    private static double StringToNumber(string s)
    {
        var t = s.Trim();
        if (t == "") return 0;
        if (t is "Infinity" or "+Infinity") return double.PositiveInfinity;
        if (t == "-Infinity") return double.NegativeInfinity;
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return long.TryParse(t[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var h) ? h : double.NaN;
        if (t.Any(c => !(char.IsAsciiDigit(c) || c is '.' or 'e' or 'E' or '+' or '-'))) return double.NaN;
        return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : double.NaN;
    }

    /// <summary>v !== '' && v != null && !isNaN(Number(v))</summary>
    public static bool IsNumeric(object? v) => v is not null && !(v is string s && s == "") && !double.IsNaN(ToNumber(v));

    /// <summary>String(v), with null as ''.</summary>
    public static string Text(object? v) => v switch
    {
        null => "",
        string s => s,
        bool b => b ? "true" : "false",
        double d => NumberText(d),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    /// <summary>String(number) as JavaScript writes it.</summary>
    public static string NumberText(double d)
    {
        if (double.IsNaN(d)) return "NaN";
        if (double.IsPositiveInfinity(d)) return "Infinity";
        if (double.IsNegativeInfinity(d)) return "-Infinity";
        if (d == Math.Floor(d) && Math.Abs(d) < 1e21) return d.ToString("0", CultureInfo.InvariantCulture);
        return d.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Boolean(v)</summary>
    public static bool Truthy(object? v) => v switch
    {
        null => false,
        bool b => b,
        double d => d != 0 && !double.IsNaN(d),
        string s => s != "",
        _ => true,
    };

    /// <summary>A JSON value as a report value.</summary>
    public static object? FromNode(JsonNode? node)
    {
        if (node is not JsonValue v) return node?.ToJsonString();
        return v.GetValueKind() switch
        {
            JsonValueKind.String => v.GetValue<string>(),
            JsonValueKind.Number => Body.AsNumber(v),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    /// <summary>A report value as JSON.</summary>
    public static JsonNode? ToNode(object? v) => v switch
    {
        null => null,
        string s => JsonValue.Create(s),
        double d => double.IsFinite(d) ? JsonValue.Create(d) : null,
        bool b => JsonValue.Create(b),
        _ => JsonValue.Create(Text(v)),
    };

    /// <summary>The number in a JSON node (strings are read like Number()); NaN when it is not one.</summary>
    public static double Num(JsonNode? node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.Number ? Body.AsNumber(v) ?? double.NaN : double.NaN;

    /// <summary>Number(node) with JavaScript's coercion (strings, booleans); NaN when it is not a number; undefined is NaN.</summary>
    public static double Coerce(JsonNode? node) => node is null ? double.NaN : ToNumber(FromNode(node));

    /// <summary>The string in a JSON node, or null when it is not a string.</summary>
    public static string? Str(JsonNode? node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

    /// <summary>JavaScript truthiness of a JSON node.</summary>
    public static bool TruthyNode(JsonNode? node) => node switch
    {
        null => false,
        JsonValue => Truthy(FromNode(node)),
        _ => true,
    };

    /// <summary>String(a).localeCompare(String(b)), close enough for sorting report rows.</summary>
    public static int LocaleCompare(string a, string b) => string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.None);

    /// <summary>Compares two values the way the report sorts do: numerically when both are numbers, else as text.</summary>
    public static int CompareValues(object? x, object? y)
    {
        x ??= "";
        y ??= "";
        if (IsNumeric(x) && IsNumeric(y))
        {
            var c = ToNumber(x) - ToNumber(y);
            return c < 0 ? -1 : c > 0 ? 1 : 0;
        }
        return LocaleCompare(Text(x), Text(y));
    }
}
