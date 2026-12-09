using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SchoolERP.Application.Modules.Settings;

/// <summary>Minimal CSV reading and writing with RFC 4180 quoting (the Node app's utils/csv.js).</summary>
public static class CsvText
{
    /// <summary>A column of a CSV file: the row key it reads and the heading it is written with.</summary>
    public sealed record Column(string Key, string Label);

    /// <summary>String(value) as JavaScript writes it: numbers without a trailing ".0", booleans as true/false, dates as YYYY-MM-DD.</summary>
    public static string Text(object? value) => value switch
    {
        null => "",
        string s => s,
        bool b => b ? "true" : "false",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        float f => ((double)f).ToString("R", CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        JsonValue jv when jv.GetValueKind() == JsonValueKind.String => jv.GetValue<string>(),
        JsonValue jv when jv.GetValueKind() == JsonValueKind.Null => "",
        JsonNode n => n.ToJsonString(),
        _ => value.ToString() ?? "",
    };

    // A cell that starts with one of these is read as a formula by Excel and Sheets, so exported text is prefixed with a quote.
    private static bool FormulaStart(string text) => text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r';

    private static string Cell(object? value)
    {
        if (value is null) return "";
        var text = Text(value);
        var isText = value is string || (value is JsonValue jv && jv.GetValueKind() == JsonValueKind.String);
        if (isText && FormulaStart(text)) text = $"'{text}";
        return text.IndexOfAny(['"', ',', '\r', '\n']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    /// <summary>The rows as CSV, headed by the columns' labels; a BOM first so Excel reads UTF-8.</summary>
    public static string Write(IReadOnlyList<Column> columns, IEnumerable<IReadOnlyDictionary<string, object?>> rows)
    {
        var lines = new List<string> { string.Join(',', columns.Select(c => Cell(c.Label))) };
        foreach (var row in rows)
            lines.Add(string.Join(',', columns.Select(c => Cell(row.TryGetValue(c.Key, out var v) ? v : null))));
        return $"﻿{string.Join("\r\n", lines)}\r\n";
    }

    /// <summary>The rows of a CSV text, each a list of cells. Blank lines are skipped.</summary>
    public static List<List<string>> Parse(string? input)
    {
        var text = input ?? "";
        if (text.StartsWith('﻿')) text = text[1..];
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else field.Append(ch);
            }
            else if (ch == '"' && field.Length == 0) quoted = true;
            else if (ch == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (ch is '\n' or '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString());
                field.Clear();
                if (row.Any(v => v.Trim() != "")) rows.Add(row);
                row = [];
            }
            else field.Append(ch);
        }
        row.Add(field.ToString());
        if (row.Any(v => v.Trim() != "")) rows.Add(row);
        return rows;
    }
}
