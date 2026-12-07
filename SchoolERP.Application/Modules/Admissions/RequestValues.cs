using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Helpers;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>
/// Reads a typed request's property by its JSON name ("fatherDob" → FatherDob). The enquiry, application and student forms
/// share long field lists (EnquiryFields.All, AdmissionRules.Fields, StudentFields.Writable) that are driven by name, so their
/// services read the request DTO through here instead of through a JSON copy of it.
/// </summary>
public static class RequestValues
{
    private static readonly ConcurrentDictionary<(Type, string), PropertyInfo?> Properties = new();

    public static PropertyInfo? PropertyOf(Type type, string key) =>
        Properties.GetOrAdd((type, key), k => k.Item1.GetProperty(k.Item2, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase));

    /// <summary>The typed value of the field (null when it was not sent or the request type has no such field).</summary>
    public static object? Of(object request, string key) => PropertyOf(request.GetType(), key)?.GetValue(request);

    /// <summary>The field as text, the way String(value) reads it: dates as YYYY-MM-DD, numbers invariant; null when not sent.</summary>
    public static string? Text(object request, string key) => TextOf(Of(request, key));

    /// <summary>String(value ?? '').trim()</summary>
    public static string Trimmed(object request, string key) => (Text(request, key) ?? "").Trim();

    /// <summary>Not sent, null or ''.</summary>
    public static bool IsBlank(object request, string key) => string.IsNullOrEmpty(Text(request, key));

    public static string? TextOf(object? value) => value switch
    {
        null => null,
        string s => s,
        bool b => b ? "true" : "false",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        JsonNode n => Body.AsString(n),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    /// <summary>Number(value) as JavaScript reads it; null when not sent, blank or not a number.</summary>
    public static double? NumberOf(object? value) => value switch
    {
        null => null,
        double d => d,
        decimal m => (double)m,
        int i => i,
        long l => l,
        bool b => b ? 1 : 0,
        _ => Body.AsNumber(JsonValue.Create(TextOf(value))),
    };

    /// <summary>A day from a typed date or from text (YYYY-MM-DD or a full timestamp); null when blank or not a date.</summary>
    public static DateOnly? DateOf(object? value) => value is DateOnly d ? d : Body.AsDate(JsonValue.Create(TextOf(value)));
}
