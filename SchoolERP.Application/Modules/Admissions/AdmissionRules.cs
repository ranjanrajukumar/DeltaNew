using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Students;
using SchoolERP.Domain.Entities;
using SchoolERP.Contracts.DTOs.Admissions;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>What every admissions screen shares (the Node app's admissions.service.js constants and checkDetails).</summary>
public static partial class AdmissionRules
{
    /// <summary>The registration details an applicant carries (a student's details less admission date, roll no and remarks).</summary>
    public static readonly IReadOnlyList<string> DetailKeys =
        StudentFields.Details.Select(f => f.Key).Where(k => k is not ("admissionDate" or "rollNo" or "remarks")).ToList();

    /// <summary>ADMISSION_FIELDS: what the office form may write on an admission.</summary>
    public static readonly IReadOnlyList<string> Fields =
    [
        "applicantName", "dob", "gender", "guardianName", "guardianPhone", "classId", "remarks", "source", "referredBy",
        "academicYear", "followUpOn", "visitOn", .. DetailKeys,
    ];

    public static readonly string[] SourceKeys = ["online", "office", "phone", "referral", "social", "other"];

    /// <summary>Allowed status moves. "enrolled" is only reachable through enrolment, which creates the student.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Transitions = new Dictionary<string, string[]>
    {
        ["draft"] = ["applied"],
        ["enquiry"] = ["applied", "rejected"],
        ["applied"] = ["approved", "waitlisted", "rejected"],
        ["waitlisted"] = ["approved", "applied", "rejected"],
        ["approved"] = ["waitlisted", "rejected"],
        ["rejected"] = ["enquiry"],
        ["enrolled"] = [],
    };

    /// <summary>The photo kinds kept on an admission (copied to the student at enrolment, removed with a purge).</summary>
    public static readonly (string Admission, string Student)[] PhotoPairs =
    [
        ("enquiry", "student"),
        .. new[] { "student_sign", "father_photo", "father_sign", "mother_photo", "mother_sign", "student_thumb" }.Select(k => ($"adm_{k}", k)),
    ];

    public static JsonArray NextStatuses(string status) =>
        new([.. (Transitions.TryGetValue(status, out var next) ? next : []).Select(s => (JsonNode?)s)]);

    public static string? ClassName(SchoolClass? c) => c is null ? null : $"{c.Name}-{c.Section}";

    /// <summary>The admission's columns as JSON (the class left out), like Sequelize's toJSON().</summary>
    public static JsonObject Json(Admission a)
    {
        var cls = a.SchoolClass;
        a.SchoolClass = null;
        var json = JsonDefaults.ToJsonObject(a);
        a.SchoolClass = cls;
        return json;
    }

    /// <summary>The applicant name split as the forms show it: first word, then the rest.</summary>
    public static (string First, string Others) SplitName(string? name)
    {
        var parts = (name ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? ("", "") : (parts[0], string.Join(' ', parts.Skip(1)));
    }

    /// <summary>Sets one admission column from a request value (converted to its type).</summary>
    public static void Set(Admission a, string key, JsonNode? value) => CrudService.Set(a, key, value?.DeepClone());

    /// <summary>
    /// The registration details follow the same rules as a student's; the applicant's own checks come with them.
    /// <paramref name="applicantName"/> replaces the form's own (the enquiry and application forms build it from first and last
    /// name); <paramref name="only"/> limits the check to those fields (the public form accepts a few). Throws 400 with the first problem.
    /// </summary>
    public static async Task CheckDetailsAsync(
        IStudentsService students, AdmissionFormRequestDto form, CancellationToken ct, string? applicantName = null, IReadOnlySet<string>? only = null)
    {
        bool Checked(string key) => only is null || only.Contains(key);
        string? Text(string key) => Checked(key) ? RequestValues.Text(form, key) : null;
        var errors = await students.ValidateDetailsAsync(
            key => (DetailKeys.Contains(key) || key is "dob" or "gender" or "guardianPhone") && Checked(key) ? RequestValues.Of(form, key) : null, ct);
        if ((Checked("applicantName") ? applicantName ?? form.ApplicantName ?? "" : "").Length > 160) errors.Add("Applicant name is too long");
        if ((Text("remarks") ?? "").Length > 255) errors.Add("Remarks must be 255 characters or fewer");
        if (Text("source") is { Length: > 0 } source && !SourceKeys.Contains(source)) errors.Add("Source is invalid");
        foreach (var (key, label) in new[] { ("followUpOn", "Follow-up date"), ("visitOn", "Visit date") })
            if (Text(key) is { Length: > 0 } day && ParseDay(day) is null) errors.Add($"{label} is invalid");
        if (errors.Count > 0) throw HttpException.BadRequest(errors[0]);
    }

    /// <summary>A YYYY-MM-DD day that is a real date; null otherwise.</summary>
    public static DateOnly? ParseDay(string? text) =>
        text is not null && Day().IsMatch(text)
        && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>A JavaScript-style number in text (100, 50.5).</summary>
    public static string Number(double n) => n.ToString("0.###############", CultureInfo.InvariantCulture);

    /// <summary>Math.round(x * 10) / 10 as JavaScript rounds it (halves up).</summary>
    public static double Round1(double x) => Math.Floor(x * 10 + 0.5) / 10;

    /// <summary>Free-text search words: at most five, each a LIKE pattern and the record number it may name.</summary>
    public static List<Interfaces.Repositories.IAdmissionRepository.SearchTerm> SearchTerms(string? q, Regex reference)
    {
        var terms = new List<Interfaces.Repositories.IAdmissionRepository.SearchTerm>();
        foreach (var term in (q ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Take(5))
        {
            var like = $"%{EscapeLike().Replace(term, m => $"\\{m.Value}")}%";
            var match = reference.Match(term);
            int? number = match.Success && int.TryParse(match.Groups[1].Value, out var r) ? r
                : Digits().IsMatch(term) ? int.Parse(term, CultureInfo.InvariantCulture) : null;
            terms.Add(new(like, number is 0 ? null : number));
        }
        return terms;
    }

    /// <summary>Number(query.page) || fallback, clamped as the Node routes do.</summary>
    public static int PageNumber(string? text, int fallback) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d != 0 && !double.IsNaN(d) ? (int)d : fallback;

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex Day();

    [GeneratedRegex(@"[\\%_]")]
    private static partial Regex EscapeLike();

    [GeneratedRegex(@"^\d{1,8}$")]
    private static partial Regex Digits();
}
