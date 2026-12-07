using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Modules.Files;

namespace SchoolERP.Application.Modules.Lms;

/// <summary>Validation and JavaScript-like value handling shared by the LMS services (lms.shared.js and the helpers of lms.service.js).</summary>
public static class LmsRules
{
    public const int MaxLessonUpload = 25 * 1024 * 1024;

    public static string Cut(string text, int max) => text.Length > max ? text[..max] : text;

    /// <summary>text.slice(0, max) || null</summary>
    public static string? CutOrNull(string? text, int max) => string.IsNullOrEmpty(text) ? null : Cut(text, max);

    /// <summary>An http(s) URL in its normalised form, or null when empty; anything else is refused with "{label} must be ...".</summary>
    public static string? SafeUrl(string? value, string label)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (Uri.TryCreate(value, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrEmpty(url.Host))
            return url.AbsoluteUri;
        throw HttpException.BadRequest($"{label} must be a valid http or https URL");
    }

    /// <summary>A due date: '' or null is none; otherwise a real YYYY-MM-DD date or "Due date must be a valid date".</summary>
    public static DateOnly? DueDate(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : throw HttpException.BadRequest("Due date must be a valid date");
    }

    /// <summary>new Date(x).toISOString().slice(0, 10): the UTC day of a timestamp.</summary>
    public static DateOnly UtcDay(DateTime value) => DateOnly.FromDateTime(value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value);

    /// <summary>A DECIMAL column as MySQL handed it to the Node app: text with two decimals ("18.00").</summary>
    public static string? DecimalText(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>A number written the way JavaScript prints it (18, 18.5).</summary>
    public static string JsNumber(double value) => value.ToString(CultureInfo.InvariantCulture);

    public static bool IsInteger(double value) => double.IsFinite(value) && value == Math.Floor(value);

    /// <summary>Number(value) for a JSON value; NaN when missing or not a number.</summary>
    public static double Number(JsonNode? node)
    {
        if (node is not JsonValue v) return double.NaN;
        switch (v.GetValueKind())
        {
            case JsonValueKind.Number:
                return double.Parse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);
            case JsonValueKind.True: return 1;
            case JsonValueKind.False: return 0;
            case JsonValueKind.Null: return 0;
            case JsonValueKind.String:
                var s = v.GetValue<string>().Trim();
                if (s.Length == 0) return 0;
                return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : double.NaN;
            default: return double.NaN;
        }
    }

    /// <summary>String(value) for a JSON value (null for a missing one).</summary>
    public static string? Text(JsonNode? node) => node switch
    {
        null => null,
        JsonValue v when v.GetValueKind() == JsonValueKind.String => v.GetValue<string>(),
        JsonValue v => v.ToJsonString(),
        JsonArray a => string.Join(',', a.Select(Text)),
        _ => "[object Object]",
    };

    /// <summary>JSON.stringify(a) === JSON.stringify(b)</summary>
    public static bool SameJson(JsonNode? a, JsonNode? b) => (a?.ToJsonString()) == (b?.ToJsonString());

    /// <summary>obj[key] for a stored JSON object (null when it is not an object or has no such key).</summary>
    public static JsonNode? Prop(JsonNode? node, string? key) =>
        key is not null && node is JsonObject o && o.TryGetPropertyValue(key, out var value) ? value : null;

    /// <summary>The questions of a stored quiz.</summary>
    public static List<JsonObject> Questions(JsonNode? questions) => questions is JsonArray a ? a.OfType<JsonObject>().ToList() : [];

    public static string QuestionType(JsonObject q) => Text(q["type"]) is { Length: > 0 } t ? t : "single_choice";

    /// <summary>Number(question.points ?? 1)</summary>
    public static double Points(JsonObject q) => q["points"] is null ? 1 : Number(q["points"]);

    /// <summary>The sum of the question points.</summary>
    public static double QuizMaxScore(JsonNode? questions) => Questions(questions).Sum(Points);

    /// <summary>
    /// Checks a lesson, part or material file from its bytes (25 MB at most) and returns its clean name and detected media type:
    /// PDF, images, Office documents, text/CSV/Markdown or MP4/MOV/M4V/WebM video.
    /// </summary>
    public static (string Name, string MimeType) CheckLessonFile(byte[] bytes, string? originalName)
    {
        if (bytes.Length == 0) throw HttpException.BadRequest("Choose a file to upload");
        if (bytes.Length > MaxLessonUpload) throw HttpException.BadRequest($"File is larger than {MaxLessonUpload / 1024 / 1024} MB");
        var name = Cut(string.IsNullOrEmpty(originalName) ? "lesson-resource" : originalName, 255);
        var ext = name.ToLowerInvariant().Split('.')[^1];
        var sniffed = FilesService.Sniff(bytes);
        bool StartsWith(params byte[] prefix) => bytes.Length >= prefix.Length && bytes.AsSpan(0, prefix.Length).SequenceEqual(prefix);
        var ftyp = bytes.Length >= 8 && bytes[4] == 'f' && bytes[5] == 't' && bytes[6] == 'y' && bytes[7] == 'p';
        var office = ext is "docx" or "xlsx" or "pptx" && StartsWith(0x50, 0x4B);
        var legacyOffice = ext is "doc" or "xls" or "ppt" && StartsWith(0xD0, 0xCF, 0x11, 0xE0);
        var textDoc = ext is "txt" or "csv" or "md" && Array.IndexOf(bytes, (byte)0, 0, Math.Min(bytes.Length, 4096)) < 0;
        var video = ext switch
        {
            "mp4" or "m4v" when ftyp => "video/mp4",
            "mov" when ftyp => "video/quicktime",
            "webm" when StartsWith(0x1A, 0x45, 0xDF, 0xA3) => "video/webm",
            _ => null,
        };
        string? mime;
        if (video is not null) mime = video;
        else if (office || legacyOffice)
            mime = ext switch
            {
                "doc" => "application/msword",
                "xls" => "application/vnd.ms-excel",
                "ppt" => "application/vnd.ms-powerpoint",
                "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            };
        else if (textDoc) mime = ext switch { "txt" => "text/plain", "csv" => "text/csv", _ => "text/markdown" };
        else if ((ext is "pdf" or "jpg" or "jpeg" or "png" or "webp" && sniffed == "application/pdf")
                 || (ext is "jpg" or "jpeg" or "png" or "webp" && sniffed is "image/jpeg" or "image/png" or "image/webp"))
            mime = sniffed;
        else mime = null;
        return mime is null
            ? throw HttpException.BadRequest("Upload PDF, image, Word, Excel, PowerPoint, text, CSV, Markdown or MP4, MOV, M4V, WebM video (up to 25 MB)")
            : (name, mime);
    }
}
