using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Domain.Entities;
using static SchoolERP.Application.Modules.Admissions.AdmissionRules;
using SchoolERP.Contracts.DTOs.Admissions;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>
/// The student application form: a draft filled in over four steps and submitted once (applicationForm.service.js). The same
/// admissions record flows on through the pipeline, so nothing is typed twice; an enquiry can be opened here too, and
/// submitting it moves that enquiry to "applied".
/// </summary>
public sealed partial class ApplicationFormService(
    IAdmissionRepository admissions, IStudentsService studentRules, IRecordExtras extras, IAdmissionChoices choices,
    IFilesService files, ISettingsReader settings, IUnitOfWork unitOfWork) : IApplicationFormService
{
    private static readonly string[] DocTypes = ["application/pdf", "image/jpeg", "image/png", "image/webp"];

    private static bool IsBlank(JsonNode? v) =>
        v is null || (v is JsonValue s && s.GetValueKind() == JsonValueKind.String && s.GetValue<string>().Trim() == "");

    /// <summary>The form fields sent: blank becomes null, text is trimmed.</summary>
    private static JsonObject Clean(AdmissionFormRequestDto form)
    {
        var data = new JsonObject();
        foreach (var f in Fields)
        {
            if (RequestValues.Of(form, f) is not { } v) continue;
            data[f] = RequestValues.TextOf(v)!.Trim() == "" ? null
                : v is string s ? s.Trim()
                : JsonDefaults.Node(v);
        }
        return data;
    }

    /// <summary>The form's own first and last name become the applicant name, the way the enquiry form does it.</summary>
    private static JsonObject WithName(AdmissionFormRequestDto form, JsonObject data)
    {
        if (form.FirstName is not null || form.LastName is not null)
            data["applicantName"] = string.Join(' ', new[] { (form.FirstName ?? "").Trim(), (form.LastName ?? "").Trim() }.Where(x => x != ""));
        return data;
    }

    /// <summary>How many fields the request carries (Node's Object.keys(body).length).</summary>
    private static int SentCount(AdmissionFormRequestDto form) =>
        typeof(AdmissionFormRequestDto).GetProperties().Count(p => p.GetValue(form) is not null);

    private static object ShapeDocument(ApplicationDocument d) => new
    {
        id = d.Id, title = d.Title, name = d.OriginalName, mimeType = d.MimeType, size = d.Size, uploadedAt = d.CreatedAt,
    };

    public async Task<JsonObject> GetAsync(int id, CancellationToken ct = default)
    {
        var a = await admissions.GetAsync(id, ct) ?? throw HttpException.NotFound("Application not found");
        var json = Json(a);
        foreach (var (key, value) in await extras.LoadAsync("admission", id, ct)) json[key] = value?.DeepClone();
        json["choices"] = AdmissionChoices.Parse(a.Choices);
        var (first, rest) = SplitName(a.ApplicantName);
        json["firstName"] = first;
        json["lastName"] = rest;
        json["documents"] = JsonDefaults.Node((await admissions.DocumentsAsync(id, ct)).Select(ShapeDocument).ToList());
        json["services"] = JsonDefaults.Node(await choices.DescribeAsync(a, ct));
        return json;
    }

    private async Task CheckYearAsync(JsonObject data, CancellationToken ct)
    {
        var year = new Body(data);
        if (!year.Truthy("academicYear")) return;
        var names = await admissions.AcademicYearNamesAsync(ct);
        if (names.Count > 0 && !names.Contains(year.Str("academicYear")!)) throw HttpException.BadRequest("Academic year is not one of the academic years");
    }

    /// <summary>Saves a draft. With no id a new draft is created; the application number comes from its record number.</summary>
    public async Task<int> SaveDraftAsync(int? id, AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        var data = WithName(form, Clean(form));
        var (extraData, error) = EnquiryFields.Clean(form);
        if (error is not null) throw HttpException.BadRequest(error);
        await CheckDetailsAsync(studentRules, form, ct, applicantName: data["applicantName"]?.GetValue<string>());
        await CheckYearAsync(data, ct);

        Admission? stored = id is { } existing ? await admissions.FindAsync(existing, ct) : null;
        if (form.Choices is not null)
        {
            var classId = new Body(data).Int("classId") ?? stored?.ClassId;
            data["choices"] = (await choices.CleanAsync(form.Choices, classId, ct)).ToJsonString();
        }

        if (id is null)
        {
            if (IsBlank(data["applicantName"])) throw HttpException.BadRequest("Enter at least the first name to save a draft");
            var created = new Admission { Status = "draft" };
            foreach (var (k, v) in data) Write(created, k, v);
            if (string.IsNullOrEmpty(created.Source)) created.Source = "office";
            await EnquiryNumbers.AssignAsync(created, settings, admissions, ct);
            admissions.Add(created);
            await unitOfWork.SaveChangesAsync(ct);
            await extras.SaveAsync("admission", created.Id, extraData, ct);
            return created.Id;
        }

        var a = stored ?? throw HttpException.NotFound("Application not found");
        if (a.Status is "enrolled" or "rejected") throw HttpException.Conflict($"A {a.Status} application cannot be changed here");
        if (data["applicantName"] is JsonValue n && n.GetValueKind() == JsonValueKind.String && n.GetValue<string>() == "") data.Remove("applicantName");
        if (!new Body(data).Truthy("source")) data.Remove("source"); // the column cannot be empty
        foreach (var (k, v) in data) Write(a, k, v);
        await unitOfWork.SaveChangesAsync(ct);
        await extras.SaveAsync("admission", a.Id, extraData, ct);
        return a.Id;
    }

    private static void Write(Admission a, string key, JsonNode? value)
    {
        if (key == "choices") a.Choices = value?.GetValue<string>();
        else Set(a, key, value);
    }

    /// <summary>What has to be filled in before an application can be submitted, as the form's own labels.</summary>
    private static List<string> MissingForSubmit(Admission a, bool years)
    {
        var need = new List<string>();
        var (first, rest) = SplitName(a.ApplicantName);
        if (first == "") need.Add("First name");
        if (rest == "") need.Add("Last name");
        if (a.Dob is null) need.Add("Date of birth");
        if (a.ClassId is null) need.Add("Grade applying for");
        if (years && string.IsNullOrEmpty(a.AcademicYear)) need.Add("Academic year");
        if (string.IsNullOrWhiteSpace(a.GuardianName)) need.Add("Primary guardian name");
        if (string.IsNullOrWhiteSpace(a.GuardianRelation)) need.Add("Relationship to student");
        if (string.IsNullOrWhiteSpace(a.GuardianPhone)) need.Add("Phone number");
        if (string.IsNullOrWhiteSpace(a.Address)) need.Add("Residential address");
        return need;
    }

    /// <summary>Saves the latest values, checks nothing required is missing and consent was given, then moves the application to "applied".</summary>
    public async Task<object> SubmitAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Application not found");
        if (a.Status is not ("draft" or "enquiry"))
            throw HttpException.Conflict(a.Status == "applied" ? "This application has already been submitted" : $"A {a.Status} application cannot be submitted");
        if (SentCount(form) > 1) await SaveDraftAsync(id, form, ct);

        var need = MissingForSubmit(a, (await admissions.AcademicYearNamesAsync(ct)).Count > 0);
        need.AddRange((await MissingDocumentsAsync(id, ct)).Select(d => $"{d} (upload)"));
        if (need.Count > 0) throw HttpException.BadRequest($"Please complete: {string.Join(", ", need)}");
        if (form.Consent != true)
            throw HttpException.BadRequest("Please confirm the information is accurate and consent to being contacted");
        a.Status = "applied";
        a.ConsentAt = DateTime.UtcNow;
        a.FollowUpOn = null;
        await unitOfWork.SaveChangesAsync(ct);
        return new { id = a.Id };
    }

    // ---------------------------------------------------------------- documents

    public async Task<object> AddDocumentAsync(int id, byte[] bytes, string? name, string? title, string? byName, CancellationToken ct = default)
    {
        var a = await admissions.GetAsync(id, ct) ?? throw HttpException.NotFound("Application not found");
        if (a.Status == "enrolled") throw HttpException.Conflict("An enrolled applicant has no application to add documents to; use the student record");
        if (bytes.Length == 0) throw HttpException.BadRequest("No file received");
        if (bytes.Length > FilesService.MaxBytes) throw HttpException.BadRequest($"A file must be {FilesService.MaxBytes / 1024 / 1024} MB or smaller");
        var mime = FilesService.Sniff(bytes);
        if (mime is null || !DocTypes.Contains(mime)) throw HttpException.BadRequest("Only PDF, JPG, PNG or WebP files are allowed");
        if (await admissions.CountDocumentsAsync(id, ct) >= 10) throw HttpException.BadRequest("An application can have at most 10 documents");
        var cleanTitle = (title ?? "").Trim();
        var doc = new ApplicationDocument
        {
            AdmissionId = id,
            Title = cleanTitle == "" ? null : cleanTitle.Length > 100 ? cleanTitle[..100] : cleanTitle,
            OriginalName = string.IsNullOrEmpty(name) ? "document" : name.Length > 255 ? name[..255] : name,
            MimeType = mime,
            Size = bytes.Length,
            Data = Convert.ToBase64String(bytes),
            UploadedByName = byName,
        };
        admissions.AddDocument(doc);
        await unitOfWork.SaveChangesAsync(ct);
        return new { id = doc.Id, title = doc.Title, name = doc.OriginalName, mimeType = mime, size = doc.Size };
    }

    public async Task<FilesService.Download> ReadDocumentAsync(int id, int docId, CancellationToken ct = default)
    {
        var doc = await admissions.FindDocumentAsync(id, docId, ct) ?? throw HttpException.NotFound("Document not found");
        return new FilesService.Download(doc.MimeType, doc.OriginalName, Convert.FromBase64String(doc.Data));
    }

    public async Task RemoveDocumentAsync(int id, int docId, CancellationToken ct = default)
    {
        if ((await admissions.GetAsync(id, ct))?.Status == "enrolled") throw HttpException.Conflict("An enrolled applicant has no application to change");
        var doc = await admissions.FindDocumentAsync(id, docId, ct) ?? throw HttpException.NotFound("Document not found");
        admissions.RemoveDocument(doc);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>The required documents (Master data → Application documents) not yet uploaded to this application.</summary>
    private async Task<List<string>> MissingDocumentsAsync(int admissionId, CancellationToken ct)
    {
        var required = await admissions.RequiredDocumentNamesAsync(ct);
        var have = (await admissions.DocumentsAsync(admissionId, ct)).Select(d => (d.Title ?? "").ToLowerInvariant()).ToHashSet();
        return required.Where(n => !have.Contains(n.ToLowerInvariant())).ToList();
    }

    /// <summary>
    /// After enrolment the application's documents become the student's documents and the applicant's photos the student's.
    /// Failures never undo the enrolment; they are reported back so the school can add the file by hand.
    /// </summary>
    public async Task<List<string>> CarryOverToStudentAsync(int admissionId, int studentId, string? byName, CancellationToken ct = default)
    {
        var problems = new List<string>();
        foreach (var d in await admissions.DocumentsWithDataAsync(admissionId, ct))
        {
            try
            {
                await files.SaveStudentFileAsync(studentId.ToString(System.Globalization.CultureInfo.InvariantCulture), "document",
                    d.Title is { Length: > 0 } t ? t : Extension().Replace(d.OriginalName, ""), d.OriginalName, Convert.FromBase64String(d.Data), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                unitOfWork.DiscardChanges();
                problems.Add($"{d.OriginalName}: {ex.Message}");
            }
        }
        foreach (var (from, to) in PhotoPairs)
        {
            var photo = await admissions.PhotoAsync(from, admissionId, ct);
            if (photo is null) continue;
            await admissions.ReplacePhotoAsync(new Photo
            {
                Entity = to, EntityId = studentId, MimeType = photo.MimeType, Size = photo.Size, OriginalName = photo.OriginalName,
                Data = photo.Data, UploadedByName = byName,
            }, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return problems;
    }

    [GeneratedRegex(@"\.[^.]+$")]
    private static partial Regex Extension();
}
