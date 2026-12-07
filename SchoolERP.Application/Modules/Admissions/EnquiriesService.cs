using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Admissions;
using SchoolERP.Domain.Entities;
using static SchoolERP.Application.Modules.Admissions.AdmissionRules;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>The enquiry desk: the list and its tiles, the enquiry form, follow-ups, and delete / restore / purge (enquiries.service.js).</summary>
public sealed partial class EnquiriesService(
    IAdmissionRepository admissions, IStudentsService studentRules, IRecordExtras extras, IUnitOfWork unitOfWork) : IEnquiriesService
{
    /// <summary>Where an enquiry came from. `online` is the public apply form.</summary>
    private static readonly Dictionary<string, string> Sources = new()
    {
        ["online"] = "Website", ["office"] = "Walk-in", ["phone"] = "Phone", ["referral"] = "Referral", ["social"] = "Social media", ["other"] = "Other",
    };
    private static readonly string[] ContactMethods = ["phone", "whatsapp", "sms", "email", "visit"];
    private static readonly Dictionary<string, string> FollowUpTypes = new()
    {
        ["phone_call"] = "Phone call", ["whatsapp"] = "WhatsApp", ["sms"] = "SMS", ["email"] = "Email", ["visit"] = "Campus visit", ["meeting"] = "Meeting",
    };
    /// <summary>Stages in which a family is still being worked with (not yet enrolled or turned away).</summary>
    private static readonly string[] Open = ["enquiry", "applied", "waitlisted", "approved"];
    private static readonly Dictionary<string, string> StageLabel = new()
    {
        ["enquiry"] = "New", ["applied"] = "Applied", ["waitlisted"] = "Waitlisted", ["approved"] = "Offered", ["enrolled"] = "Converted", ["rejected"] = "Closed",
    };
    private const int MaxPage = 100;

    private static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static object Shape(Admission a, IReadOnlyDictionary<int, string> staff, bool hasPhoto)
    {
        var due = a.FollowUpOn is { } f && f <= Clock.Today() && Open.Contains(a.Status);
        return new
        {
            id = a.Id,
            deletedAt = a.DeletedAt,
            deletedByName = a.DeletedByName,
            enquiryId = $"ENQ-{a.CreatedAt.ToLocalTime().Year}-{a.Id:D4}",
            applicantName = a.ApplicantName,
            classId = a.ClassId,
            className = ClassName(a.SchoolClass),
            guardianName = new[] { a.GuardianName, a.FatherName, a.MotherName }.FirstOrDefault(v => !string.IsNullOrEmpty(v)),
            guardianPhone = new[] { a.GuardianPhone, a.FatherPhone, a.MotherPhone }.FirstOrDefault(v => !string.IsNullOrEmpty(v)),
            email = a.Email,
            source = a.Source,
            sourceLabel = Sources.GetValueOrDefault(a.Source, "Other"),
            createdAt = a.CreatedAt,
            enquiryDate = a.EnquiryOn is { } on ? Iso(on) : a.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            status = a.Status,
            academicYear = a.AcademicYear,
            assignedToId = a.AssignedToId,
            assignedToName = a.AssignedToId is { } s ? staff.GetValueOrDefault(s) : null,
            preferredContact = a.PreferredContact,
            followUpType = a.FollowUpType,
            followUpTypeLabel = a.FollowUpType is { } t ? FollowUpTypes.GetValueOrDefault(t) : null,
            followUpNote = a.FollowUpNote,
            stageLabel = due ? "Follow-up" : StageLabel.GetValueOrDefault(a.Status),
            followUpDue = due,
            followUpOn = a.FollowUpOn,
            visitOn = a.VisitOn,
            lastContactedOn = a.LastContactedOn,
            remarks = a.Remarks,
            nextStatuses = NextStatuses(a.Status),
            hasPhoto,
        };
    }

    /// <summary>
    /// One page of enquiries filtered by tab, class, stage, source, dates and free text (child's or parent's name, any phone,
    /// the email, or the enquiry number ENQ-2026-0012 or just 12).
    /// </summary>
    public async Task<object> ListAsync(IReadOnlyDictionary<string, string?> query, CancellationToken ct = default)
    {
        string? Q(string key) => query.GetValueOrDefault(key) is { Length: > 0 } v ? v : null;
        var size = Math.Min(Math.Max(PageNumber(Q("pageSize"), 10), 1), MaxPage);
        var page = Math.Max(PageNumber(Q("page"), 1), 1);
        DateOnly? from = null, to = null;
        if (Q("from") is { } f && (from = ParseDay(f)) is null || Q("to") is { } t && (to = ParseDay(t)) is null)
            throw HttpException.BadRequest("Dates must look like 2026-10-24");
        if (Q("stage") is { } stage && !Transitions.ContainsKey(stage)) throw HttpException.BadRequest("Unknown stage");
        if (Q("source") is { } source && !Sources.ContainsKey(source)) throw HttpException.BadRequest("Unknown source");
        int? classId = Q("classId") is { } c ? int.TryParse(c, out var n) ? n : -1 : null;

        var filter = new IAdmissionRepository.EnquiryFilter(
            Q("tab"), Clock.Today(), classId, Q("stage"), Q("source"), from, to, Q("visit") is not null, SearchTerms(Q("q"), EnqRef()));
        var staff = await admissions.StaffNamesAsync(ct);
        var (rows, total) = await admissions.PageEnquiriesAsync(filter, (page - 1) * size, size, ct);
        var photos = await admissions.WithPhotoAsync("enquiry", rows.Select(r => r.Id).ToList(), ct);
        return new { rows = rows.Select(r => Shape(r, staff, photos.Contains(r.Id))).ToList(), total, page, pageSize = size };
    }

    private static double? Pct(int now, int before) => before > 0 ? Round1((double)(now - before) / before * 100) : null;

    /// <summary>Tiles and tab counts. Trends compare this calendar month with the one before.</summary>
    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);
        var total = await admissions.CountEnquiryTabAsync(null, today, ct);
        var received = await admissions.CountReceivedAsync(thisMonth, null, ct);
        var receivedBefore = await admissions.CountReceivedAsync(lastMonth, thisMonth, ct);
        var followup = await admissions.CountEnquiryTabAsync("followup", today, ct);
        var converted = await admissions.CountEnrolledAsync(thisMonth, null, ct);
        var convertedBefore = await admissions.CountEnrolledAsync(lastMonth, thisMonth, ct);
        return new
        {
            total,
            receivedThisMonth = received,
            receivedTrend = Pct(received, receivedBefore),
            needsFollowUp = followup,
            visitsScheduled = await admissions.CountVisitsAsync(today, ct),
            convertedThisMonth = converted,
            convertedTrend = Pct(converted, convertedBefore),
            tabs = new
            {
                all = total,
                @new = await admissions.CountEnquiryTabAsync("new", today, ct),
                followup,
                converted = await admissions.CountEnquiryTabAsync("converted", today, ct),
                deleted = await admissions.CountEnquiryTabAsync("deleted", today, ct),
            },
        };
    }

    private static DateOnly ValidDay(string? value, string label)
    {
        var d = ParseDay(value) ?? throw HttpException.BadRequest($"{label} must look like 2026-10-24");
        if (d < Clock.Today()) throw HttpException.BadRequest($"{label} cannot be in the past");
        return d;
    }

    /// <summary>
    /// Records a contact and/or plans the next steps: a follow-up date, a campus visit date, a note. A date sent as null or '' is
    /// cleared; a field left out (or null) stays as it is. `contacted` stamps today as the last contact. The note is added to the
    /// remarks, keeping the latest 255 characters.
    /// </summary>
    public async Task PlanFollowUpAsync(int id, EnquiryFollowUpRequestDto request, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Enquiry not found");
        if (!Open.Contains(a.Status)) throw HttpException.Conflict($"A {a.Status} enquiry has nothing left to follow up");
        var changed = false;
        if (request.FollowUpOn is { } followUpOn) { a.FollowUpOn = followUpOn == "" ? null : ValidDay(followUpOn, "Follow-up date"); changed = true; }
        if (request.VisitOn is { } visitOn) { a.VisitOn = visitOn == "" ? null : ValidDay(visitOn, "Visit date"); changed = true; }
        if (request.FollowUpType is { } type)
        {
            if (type != "" && !FollowUpTypes.ContainsKey(type)) throw HttpException.BadRequest("Follow-up type is invalid");
            a.FollowUpType = type != "" ? type : null;
            changed = true;
        }
        if (request.FollowUpNote is { } note)
        {
            if (note.Length > 200) throw HttpException.BadRequest("The reminder must be 200 characters or fewer");
            a.FollowUpNote = note.Trim() is { Length: > 0 } n ? n : null;
            changed = true;
        }
        if (request.Contacted == true) { a.LastContactedOn = Clock.Today(); changed = true; }
        var text = (request.Note ?? "").Trim();
        if (text != "")
        {
            if (text.Length > 200) throw HttpException.BadRequest("The note must be 200 characters or fewer");
            var remarks = $"{(string.IsNullOrEmpty(a.Remarks) ? "" : $"{a.Remarks} | ")}{Clock.TodayText()}: {text}";
            a.Remarks = remarks.Length > 255 ? remarks[^255..] : remarks;
            changed = true;
        }
        if (!changed) throw HttpException.BadRequest("Nothing to save");
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- the enquiry form

    /// <summary>
    /// Checks the enquiry form and turns it into the columns to save. Required: first and last name, grade, academic year (once
    /// any exist), parent name, phone and source. <paramref name="stored"/> is the saved row when editing, so an unchanged past
    /// follow-up date is not rejected.
    /// </summary>
    private async Task<(JsonObject Columns, JsonObject Extras)> EnquiryDataAsync(AdmissionFormRequestDto form, Admission? stored, CancellationToken ct)
    {
        string T(string key) => RequestValues.Trimmed(form, key);
        var missing = new List<string>();
        var first = T("firstName");
        var last = T("lastName");
        if (first == "") missing.Add("Student first name");
        if (last == "") missing.Add("Student last name");
        if (form.ClassId is null or 0) missing.Add("Grade applying for");
        var years = await admissions.AcademicYearNamesAsync(ct);
        if (years.Count > 0 && T("academicYear") == "") missing.Add("Academic year");
        if (T("guardianName") == "") missing.Add("Parent / guardian name");
        if (T("guardianPhone") == "") missing.Add("Phone number");
        if (T("source") == "") missing.Add("Enquiry source");
        if (missing.Count > 0) throw HttpException.BadRequest($"{string.Join(", ", missing)} {(missing.Count == 1 ? "is" : "are")} required");

        if (years.Count > 0 && !years.Contains(T("academicYear"))) throw HttpException.BadRequest("Choose one of the academic years");
        var classId = form.ClassId!.Value;
        if (!await admissions.ClassExistsAsync(classId, ct)) throw HttpException.BadRequest("Grade does not exist");
        int? assignedToId = form.AssignedToId is 0 ? null : form.AssignedToId;
        if (assignedToId is { } sid)
        {
            var person = await admissions.StaffAsync(sid, ct);
            if (person is null || person.Status != "active") throw HttpException.BadRequest("Assigned to must be an active staff member");
        }
        if (T("preferredContact") != "" && !ContactMethods.Contains(form.PreferredContact)) throw HttpException.BadRequest("Preferred contact method is invalid");
        if (T("followUpType") != "" && !FollowUpTypes.ContainsKey(form.FollowUpType!)) throw HttpException.BadRequest("Follow-up type is invalid");
        if ((form.FollowUpNote ?? "").Length > 200) throw HttpException.BadRequest("The internal reminder must be 200 characters or fewer");
        if (T("enquiryOn") != "")
        {
            var on = ParseDay(form.EnquiryOn) ?? throw HttpException.BadRequest("Enquiry date must look like 2026-10-24");
            if (on > Clock.Today()) throw HttpException.BadRequest("The enquiry date cannot be in the future");
        }
        if (T("followUpOn") != "" && ParseDay(form.FollowUpOn) != stored?.FollowUpOn) ValidDay(form.FollowUpOn, "Follow-up date");

        var applicantName = $"{first} {last}";
        // dates of birth, gender, phone and email follow the usual rules
        await CheckDetailsAsync(studentRules, form, ct, applicantName: applicantName);
        var (extraData, error) = EnquiryFields.Clean(form);
        if (error is not null) throw HttpException.BadRequest(error);

        JsonNode? OrNull(string key) => T(key) is { Length: > 0 } v ? v : null;
        var columns = new JsonObject();
        // the registration details (parents' names, nationality, religion...) the form sends along
        foreach (var key in DetailKeys) if (RequestValues.Of(form, key) is not null) columns[key] = OrNull(key);
        columns["applicantName"] = applicantName;
        columns["dob"] = OrNull("dob");
        columns["gender"] = OrNull("gender");
        columns["classId"] = classId;
        columns["academicYear"] = OrNull("academicYear");
        columns["previousSchool"] = OrNull("previousSchool");
        columns["guardianName"] = T("guardianName");
        columns["guardianRelation"] = OrNull("guardianRelation");
        columns["guardianPhone"] = T("guardianPhone");
        columns["email"] = OrNull("email");
        columns["address"] = OrNull("address");
        columns["source"] = T("source");
        columns["assignedToId"] = assignedToId;
        columns["enquiryOn"] = OrNull("enquiryOn") ?? Clock.TodayText();
        columns["preferredContact"] = OrNull("preferredContact");
        columns["remarks"] = OrNull("remarks");
        columns["followUpOn"] = OrNull("followUpOn");
        columns["followUpType"] = OrNull("followUpType");
        columns["followUpNote"] = OrNull("followUpNote");
        return (columns, extraData);
    }

    private static void Write(Admission a, JsonObject columns)
    {
        foreach (var (key, value) in columns) Set(a, key, value);
    }

    public async Task<int> CreateAsync(AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        if (!Sources.ContainsKey(RequestValues.Trimmed(form, "source"))) throw HttpException.BadRequest("Choose where the enquiry came from");
        var (columns, extraData) = await EnquiryDataAsync(form, null, ct);
        return await unitOfWork.InTransactionAsync(async () =>
        {
            var a = new Admission();
            Write(a, columns);
            admissions.Add(a);
            await unitOfWork.SaveChangesAsync(ct);
            await extras.SaveAsync("admission", a.Id, extraData, ct);
            return a.Id;
        }, ct);
    }

    /// <summary>Everything the enquiry form shows, for editing.</summary>
    public async Task<JsonObject> GetAsync(int id, CancellationToken ct = default)
    {
        var a = await admissions.GetWithClassAsync(id, ct) ?? throw HttpException.NotFound("Enquiry not found");
        var json = Json(a);
        foreach (var (key, value) in await extras.LoadAsync("admission", a.Id, ct)) json[key] = value?.DeepClone();
        var (first, rest) = SplitName(a.ApplicantName);
        json["firstName"] = first;
        json["lastName"] = rest;
        json["enquiryOn"] = a.EnquiryOn is { } on ? Iso(on) : a.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return json;
    }

    public async Task UpdateAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Enquiry not found");
        if (!Sources.ContainsKey(RequestValues.Trimmed(form, "source"))) throw HttpException.BadRequest("Choose where the enquiry came from");
        var (columns, extraData) = await EnquiryDataAsync(form, a, ct);
        await unitOfWork.InTransactionAsync(async () =>
        {
            Write(a, columns);
            await unitOfWork.SaveChangesAsync(ct);
            await extras.SaveAsync("admission", a.Id, extraData, ct);
            return true;
        }, ct);
    }

    /// <summary>Soft delete: the enquiry leaves every list and report but stays in the database, so it can be restored.</summary>
    public async Task SoftDeleteAsync(int id, string? byName, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Enquiry not found");
        // A converted enquiry can be deleted too: the student it created is a separate record and is not touched.
        a.DeletedByName = byName;
        admissions.Remove(a);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var a = await admissions.FindIncludingDeletedAsync(id, ct);
        if (a?.DeletedAt is null) throw HttpException.NotFound("That enquiry is not in the deleted list");
        a.DeletedAt = null;
        a.DeletedByName = null;
        a.Delstatus = false;
        a.Authdel = null;
        a.Delondt = null;
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Removes a soft-deleted enquiry for good, together with its photos and documents.</summary>
    public async Task PurgeAsync(int id, CancellationToken ct = default)
    {
        var a = await admissions.FindIncludingDeletedAsync(id, ct);
        if (a?.DeletedAt is null) throw HttpException.Conflict("Delete the enquiry first; only deleted enquiries can be removed permanently");
        await admissions.PurgeAsync(a.Id, PhotoPairs.Select(p => p.Admission).ToList(), ct);
    }

    [GeneratedRegex(@"^enq-?\d{4}-?(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex EnqRef();
}
