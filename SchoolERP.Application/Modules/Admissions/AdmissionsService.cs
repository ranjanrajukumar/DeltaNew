using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Admissions;
using SchoolERP.Domain.Entities;
using static SchoolERP.Application.Modules.Admissions.AdmissionRules;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>
/// Admission records and their pipeline: status moves, enrolment, entrance tests, interviews, offers, the applications list and
/// summaries, and the website's public enquiry form (admissions.service.js, admissionSteps.service.js, applications.service.js,
/// public.routes.js).
/// </summary>
public sealed partial class AdmissionsService(
    IAdmissionRepository admissions, IStudentRepository students, IEnrolmentRepository enrolment, IStudentsService studentRules,
    IRecordExtras extras, IFeeBilling billing, IAdmissionChoices choices, IApplicationFormService form, ISettingsReader settings,
    IStudentLoginService logins, IUnitOfWork unitOfWork) : IAdmissionsService
{
    /// <summary>Days a family has to confirm an offer when no date was set.</summary>
    private const int OfferDays = 14;
    private const int MaxPage = 100;
    private static readonly string[] Stages = ["review", "assessment", "offer", "enrolled", "draft"];
    private static readonly string[] InterviewResults = ["pending", "recommended", "not_recommended"];
    private static readonly string[] PublicExtra =
        ["middleName", "fatherName", "fatherPhone", "motherName", "motherPhone", "email", "address", "city", "state", "pincode", "previousSchool", "previousClass", "nationality"];

    /// <summary>What the public form is checked on: its extra fields plus the applicant's own.</summary>
    private static readonly IReadOnlySet<string> PublicChecked =
        new HashSet<string>([.. PublicExtra, "dob", "gender", "guardianPhone", "applicantName", "remarks"]);

    private static readonly Dictionary<string, string> SourceLabel = new()
    {
        ["online"] = "Online application", ["office"] = "Walk-in", ["phone"] = "Phone", ["referral"] = "Referral", ["social"] = "Social media", ["other"] = "Other",
    };
    private static readonly Dictionary<string, string> StageLabel = new()
    {
        ["review"] = "Under review", ["assessment"] = "Assessment", ["offer"] = "Offer sent", ["enrolled"] = "Enrolled", ["closed"] = "Closed", ["enquiry"] = "Enquiry", ["draft"] = "Draft",
    };

    /// <summary>Not sent, null or ''.</summary>
    private static bool Blank(string? value) => string.IsNullOrEmpty(value);

    private static JsonObject Shape(Admission a)
    {
        var json = Json(a);
        json["className"] = ClassName(a.SchoolClass);
        json["nextStatuses"] = NextStatuses(a.Status);
        return json;
    }

    /// <summary>Copies the office form's fields that were sent; '' clears a column.</summary>
    private static void ApplyFields(Admission a, AdmissionFormRequestDto form)
    {
        foreach (var key in Fields)
            if (RequestValues.Of(form, key) is { } v)
                CrudService.SetValue(a, key, v is "" ? null : v);
    }

    // ---------------------------------------------------------------- records

    public async Task<List<JsonObject>> ListAsync(string? status, CancellationToken ct = default) =>
        (await admissions.ListWithClassAsync(string.IsNullOrEmpty(status) ? null : status, ct)).Select(Shape).ToList();

    public async Task<int> CreateAsync(AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(form.ApplicantName)) throw HttpException.BadRequest("Applicant name is required");
        await CheckDetailsAsync(studentRules, form, ct);
        var a = new Admission();
        ApplyFields(a, form);
        await EnquiryNumbers.AssignAsync(a, settings, admissions, ct);
        admissions.Add(a);
        await unitOfWork.SaveChangesAsync(ct);
        return a.Id;
    }

    public async Task UpdateAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Admission not found");
        if (a.Status == "enrolled") throw HttpException.Conflict("An enrolled applicant can only be edited on the student record");
        await CheckDetailsAsync(studentRules, form, ct);
        ApplyFields(a, form);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ChangeStatusAsync(int id, string? status, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Admission not found");
        if (status is null || !Transitions[a.Status].Contains(status))
            throw HttpException.Conflict($"Cannot move from {a.Status} to {status ?? "undefined"}");
        // The application form is where the required details are collected; an enquiry cannot skip it.
        if (status == "applied" && a.Status is "enquiry" or "draft")
            throw HttpException.Conflict("Submit the student application first (Apply on the enquiry)");
        if (status == "approved" && a.ClassId is null) throw HttpException.BadRequest("Choose the class applied for before approving");
        // An offer always carries a confirm-by date, so it can expire and free the seat.
        if (status == "approved" && a.OfferExpiry is null) a.OfferExpiry = Clock.Today().AddDays(OfferDays);
        a.Status = status;
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- enrolment

    private static readonly Dictionary<string, (PropertyInfo From, PropertyInfo To)> Carried = DetailKeys.ToDictionary(
        k => k,
        k =>
        {
            var name = char.ToUpperInvariant(k[0]) + k[1..];
            return (typeof(Admission).GetProperty(name)!, typeof(Student).GetProperty(name)!);
        });

    /// <summary>
    /// Turns an approved applicant into a student in the applied-for class, creates their login and bills the class fee
    /// structure, all in one transaction. Then the application's documents and photos and the family's choices are carried
    /// over; a failure there never undoes the enrolment, it is reported back instead.
    /// </summary>
    public async Task<JsonObject> EnrollAsync(int id, AdmissionEnrollRequestDto request, string? byName, CancellationToken ct = default)
    {
        var result = await unitOfWork.InTransactionAsync(async () =>
        {
            var a = await admissions.LockAsync(id, ct) ?? throw HttpException.NotFound("Admission not found");
            if (a.Status != "approved") throw HttpException.Conflict("Only approved applicants can be enrolled");
            if (a.OfferExpiry is { } expiry && expiry < Clock.Today())
                throw HttpException.Conflict($"The offer expired on {expiry:yyyy-MM-dd}. Extend the date under Admission Offers first.");

            var (first, rest) = SplitName(a.ApplicantName);
            var existingStudent = a.StudentId is { } linkedId
                ? await students.FindAsync(linkedId, ct) ?? throw HttpException.Conflict("The linked registration no longer exists")
                : null;
            var wasExisting = existingStudent is not null;
            var requestedNo = request.AdmissionNo?.Trim();
            if (wasExisting && requestedNo is { Length: > 0 } && requestedNo != existingStudent!.AdmissionNo
                && await students.AdmissionNoExistsAsync(requestedNo, ct))
                throw HttpException.Conflict("That admission number is already in use");
            var admissionNo = requestedNo is { Length: > 0 } ? requestedNo : existingStudent?.AdmissionNo ?? await NextAdmissionNoAsync(ct);
            var student = existingStudent ?? new Student();
            var needsInitialBilling = !wasExisting || student.Status == "inactive" && student.RegistrationStatus == "pending";
            student.AdmissionNo = admissionNo;
            student.FirstName = first;
            student.LastName = rest == "" ? "-" : rest;
            student.Dob = a.Dob;
            student.Gender = a.Gender;
            student.GuardianName = a.GuardianName;
            student.GuardianPhone = a.GuardianPhone;
            student.ClassId = a.ClassId;
            student.Status = "active";
            student.RegistrationStatus = "complete";
            // Everything collected on the application carries over to the student record.
            foreach (var (key, (from, to)) in Carried)
                if (key != "middleName" || !string.IsNullOrEmpty(a.MiddleName)) to.SetValue(student, from.GetValue(a));
            student.Remarks = a.Remarks;
            student.AdmissionDate = Clock.Today();
            if (!wasExisting) students.Add(student);
            await unitOfWork.SaveChangesAsync(ct);

            // the personal, parent, contact, address, qualification and official details collected at enquiry and application
            var carried = await extras.LoadAsync("admission", a.Id, ct);
            var values = new JsonObject();
            foreach (var key in EnquiryFields.StudentExtraKeys)
                if (carried.TryGetPropertyValue(key, out var v)) values[key] = v?.DeepClone();
            values["source"] = a.Source;
            values["referredBy"] = a.ReferredBy;
            await extras.SaveAsync("student", student.Id, values, ct);

            var login = await students.LoginOfAsync(student.Id, ct) is null
                ? await logins.CreateLoginAsync(student, ct) // shown once to the office
                : null;
            var items = needsInitialBilling && a.ClassId is { } classId ? await enrolment.StructureAsync(classId, ct) : [];
            foreach (var item in items) await billing.BillStudentsAsync([student.Id], item.Title, item.Amount, item.DueDate, ct);

            a.Status = "enrolled";
            a.StudentId = student.Id;
            a.EnrolledOn = Clock.Today();
            a.FollowUpOn = null;
            await unitOfWork.SaveChangesAsync(ct);
            return new JsonObject
            {
                ["studentId"] = student.Id,
                ["admissionNo"] = student.AdmissionNo,
                ["feesBilled"] = items.Count,
                ["studentLogin"] = login,
            };
        }, ct);

        var studentId = result["studentId"]!.GetValue<int>();
        var notCopied = await form.CarryOverToStudentAsync(id, studentId, byName, ct);
        var admission = await admissions.GetAsync(id, ct);
        var followUps = admission is null ? [] : await choices.ApplyAsync(admission, studentId, ct);
        if (notCopied.Count > 0) result["notCopied"] = new JsonArray([.. notCopied.Select(s => (JsonNode?)s)]);
        if (followUps.Count > 0) result["followUps"] = new JsonArray([.. followUps.Select(s => (JsonNode?)s)]);
        return result;
    }

    private async Task<string> NextAdmissionNoAsync(CancellationToken ct) =>
        await Numbering.NextAsync(
            await settings.GetStringAsync("numbering.admission", ct),
            async () => await students.MaxIdAsync(ct),
            async candidate => await students.AdmissionNoExistsAsync(candidate, ct));

    /// <summary>Turns a registration into a submitted application, reusing its linked enquiry or draft when one exists.</summary>
    public async Task<JsonObject> TransferStudentAsync(int studentId, CancellationToken ct = default) =>
        await unitOfWork.InTransactionAsync(async () =>
        {
            var student = await students.FindAsync(studentId, ct) ?? throw HttpException.NotFound("Student registration not found");
            var linked = await admissions.AdmissionsForStudentsAsync([studentId], ct);
            if (linked.Any(a => a.Status == "enrolled"))
                throw HttpException.Conflict("This registration is already enrolled");

            var target = linked.FirstOrDefault(a => a.Status == "draft")
                ?? linked.FirstOrDefault(a => a.Status == "enquiry");
            if (target is null && linked.Any(a => a.Status is "applied" or "waitlisted" or "approved"))
            {
                var existing = linked.First(a => a.Status is "applied" or "waitlisted" or "approved");
                return new JsonObject { ["admissionId"] = existing.Id, ["status"] = existing.Status, ["alreadyTransferred"] = true };
            }

            var studentExtras = await extras.LoadAsync("student", studentId, ct);
            var extrasToSave = new JsonObject();
            foreach (var key in EnquiryFields.StudentExtraKeys)
                if (studentExtras.TryGetPropertyValue(key, out var value)) extrasToSave[key] = value?.DeepClone();
            foreach (var key in new[] { "source", "referredBy" })
                if (studentExtras.TryGetPropertyValue(key, out var value)) extrasToSave[key] = value?.DeepClone();

            var wasNew = target is null;
            // The list above is read-only: load the linked record tracked, or the changes below are never saved.
            var admission = target is null
                ? new Admission { Status = "draft", Source = "office" }
                : await admissions.FindAsync(target.Id, ct) ?? throw HttpException.NotFound("Admission not found");
            admission.ApplicantName = string.Join(' ', new[] { student.FirstName, student.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name) && name != "-"));
            admission.Dob = student.Dob;
            admission.Gender = student.Gender;
            admission.GuardianName = student.GuardianName;
            admission.GuardianPhone = student.GuardianPhone;
            admission.ClassId = student.ClassId;
            admission.Remarks = student.Remarks is { Length: > 255 } remarks ? remarks[..255] : student.Remarks;
            admission.StudentId = student.Id;
            // A registration already holds the student's details, so it goes straight in as a submitted application:
            // the application form's required fields and consent are not asked for again.
            admission.Status = "applied";
            admission.FollowUpOn = null;
            var source = studentExtras.TryGetPropertyValue("source", out var sourceValue) ? sourceValue?.ToString() : null;
            if (!string.IsNullOrWhiteSpace(source) && SourceLabel.ContainsKey(source)) admission.Source = source;
            var referredBy = studentExtras.TryGetPropertyValue("referredBy", out var referredValue) ? referredValue?.ToString() : null;
            admission.ReferredBy = string.IsNullOrWhiteSpace(referredBy) ? admission.ReferredBy : referredBy;

            foreach (var key in DetailKeys)
            {
                var name = char.ToUpperInvariant(key[0]) + key[1..];
                var from = typeof(Student).GetProperty(name);
                var to = typeof(Admission).GetProperty(name);
                if (from is not null && to is not null) to.SetValue(admission, from.GetValue(student));
            }

            if (wasNew)
            {
                await EnquiryNumbers.AssignAsync(admission, settings, admissions, ct);
                admissions.Add(admission);
            }
            await unitOfWork.SaveChangesAsync(ct);
            await extras.SaveAsync("admission", admission.Id, extrasToSave, ct);
            return new JsonObject { ["admissionId"] = admission.Id, ["status"] = admission.Status, ["alreadyTransferred"] = false };
        }, ct);

    // ---------------------------------------------------------------- tests, interviews, offers

    private async Task<Admission> OpenAsync(int id, CancellationToken ct)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Admission not found");
        if (a.Status is "enrolled" or "rejected") throw HttpException.Conflict($"A {a.Status} applicant cannot be changed here");
        return a;
    }

    /// <summary>Tests and interviews are for applicants whose application has been submitted, not for plain enquiries or drafts.</summary>
    private async Task<Admission> OpenForAssessmentAsync(int id, CancellationToken ct)
    {
        var a = await OpenAsync(id, ct);
        if (a.Status is not ("applied" or "waitlisted" or "approved"))
            throw HttpException.Conflict("Submit the student application before scheduling a test or interview");
        return a;
    }

    private static DateOnly DateOf(string? text) => Body.AsDate(JsonValue.Create(text)) ?? throw HttpException.BadRequest("Invalid value in the request");

    /// <summary>Number(text) as JavaScript reads it; NaN when it is not a number.</summary>
    private static double NumberOf(string text) => Body.AsNumber(JsonValue.Create(text)) ?? double.NaN;

    /// <summary>Entrance test: a date, then the marks once it is taken. Marks cannot exceed the maximum.</summary>
    public async Task SetTestAsync(int id, AdmissionTestRequestDto request, CancellationToken ct = default)
    {
        var a = await OpenForAssessmentAsync(id, ct);
        if (Blank(request.TestDate)) throw HttpException.BadRequest("Test date is required");
        var max = Blank(request.TestMaxMarks) ? 100 : NumberOf(request.TestMaxMarks!);
        if (!(max > 0)) throw HttpException.BadRequest("Maximum marks must be above zero");
        var testDate = DateOf(request.TestDate);
        double? marks;
        if (request.TestMarks is null)
        {
            // Not sent (the Process steps panel only schedules): keep the marks already entered, unless the test
            // was moved to a day still ahead, which means it has not been taken yet.
            marks = a.TestMarks is { } kept && testDate <= Clock.Today() ? (double)kept : null;
            if (marks is { } k && k > max) throw HttpException.BadRequest($"Marks already entered ({Number(k)}) are above {Number(max)}");
        }
        else
        {
            marks = Blank(request.TestMarks) ? null : NumberOf(request.TestMarks);
            if (marks is { } m && !(m >= 0 && m <= max)) throw HttpException.BadRequest($"Marks must be between 0 and {Number(max)}");
            if (marks is not null && testDate > Clock.Today()) throw HttpException.BadRequest("Marks cannot be entered for a test that is still in the future");
        }
        a.TestDate = testDate;
        a.TestMarks = marks is { } mm ? (decimal)mm : null;
        a.TestMaxMarks = (decimal)max;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ClearTestAsync(int id, CancellationToken ct = default)
    {
        var a = await OpenAsync(id, ct);
        (a.TestDate, a.TestMarks, a.TestMaxMarks) = (null, null, null);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Interview: date, time, panel; the result is recorded afterwards.</summary>
    public async Task SetInterviewAsync(int id, AdmissionInterviewRequestDto request, CancellationToken ct = default)
    {
        var a = await OpenForAssessmentAsync(id, ct);
        if (Blank(request.InterviewDate)) throw HttpException.BadRequest("Interview date is required");
        if (Blank(request.InterviewTime)) throw HttpException.BadRequest("Interview time is required");
        var time = request.InterviewTime!;
        if (!Time().IsMatch(time)) throw HttpException.BadRequest("Time must look like 14:30");
        if (Blank(request.InterviewPanel)) throw HttpException.BadRequest("Interview panel is required");
        var date = DateOf(request.InterviewDate);
        string result;
        if (request.InterviewResult is null)
        {
            // Not sent (the Process steps panel only schedules): keep the result already recorded, unless the
            // interview was moved to a day still ahead.
            result = date <= Clock.Today() && !Blank(a.InterviewResult) ? a.InterviewResult! : "pending";
        }
        else
        {
            result = Blank(request.InterviewResult) ? "pending" : request.InterviewResult;
            if (!InterviewResults.Contains(result)) throw HttpException.BadRequest("Unknown interview result");
            if (result != "pending" && date > Clock.Today())
                throw HttpException.BadRequest("A result cannot be recorded for an interview that is still in the future");
        }
        a.InterviewDate = date;
        a.InterviewTime = time;
        a.InterviewPanel = request.InterviewPanel!.Trim();
        a.InterviewResult = result;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ClearInterviewAsync(int id, CancellationToken ct = default)
    {
        var a = await OpenAsync(id, ct);
        (a.InterviewDate, a.InterviewTime, a.InterviewPanel, a.InterviewResult) = (null, null, null, null);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>An offer is an approved applicant; the expiry is the date the family must confirm by.</summary>
    public async Task SetOfferExpiryAsync(int id, AdmissionOfferRequestDto request, CancellationToken ct = default)
    {
        var a = await admissions.FindAsync(id, ct) ?? throw HttpException.NotFound("Admission not found");
        if (a.Status != "approved") throw HttpException.Conflict("Only approved applicants have an offer");
        DateOnly? expiry = Blank(request.OfferExpiry) ? null : DateOf(request.OfferExpiry);
        if (expiry < Clock.Today()) throw HttpException.BadRequest("The expiry date cannot be in the past");
        a.OfferExpiry = expiry;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static Dictionary<string, object?> Named(Admission a) => new()
    {
        ["id"] = a.Id, ["applicantName"] = a.ApplicantName, ["guardianName"] = a.GuardianName, ["guardianPhone"] = a.GuardianPhone,
        ["className"] = ClassName(a.SchoolClass), ["status"] = a.Status,
    };

    private static Dictionary<string, object?> With(Dictionary<string, object?> d, params (string, object?)[] more)
    {
        foreach (var (k, v) in more) d[k] = v;
        return d;
    }

    public async Task<List<object>> TestsAsync(CancellationToken ct = default) =>
        (await admissions.TestsAsync(ct)).Select(a => (object)With(Named(a),
            ("testDate", a.TestDate), ("testMarks", a.TestMarks), ("testMaxMarks", a.TestMaxMarks),
            ("percent", a.TestMarks is { } m && a.TestMaxMarks is { } x && x != 0 ? Round1((double)(m / x) * 100) : null))).ToList();

    public async Task<List<object>> InterviewsAsync(CancellationToken ct = default) =>
        (await admissions.InterviewsAsync(ct)).Select(a => (object)With(Named(a),
            ("interviewDate", a.InterviewDate), ("interviewTime", a.InterviewTime), ("interviewPanel", a.InterviewPanel),
            ("interviewResult", a.InterviewResult))).ToList();

    public async Task<List<object>> OffersAsync(CancellationToken ct = default) =>
        (await admissions.OffersAsync(ct)).Select(a => (object)With(Named(a),
            ("offerExpiry", a.OfferExpiry), ("expired", a.OfferExpiry is { } e && e < Clock.Today()))).ToList();

    /// <summary>Funnel and workload figures for the admission team.</summary>
    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var rows = await admissions.ListWithClassAsync(null, ct);
        var today = Clock.Today();
        int Count(Func<Admission, bool> f) => rows.Count(f);
        var decided = Count(a => a.Status is "approved" or "enrolled" or "rejected");
        var scored = rows.Where(a => a.TestMarks is not null && a.TestMaxMarks is { } x && x != 0).ToList();
        var byClass = rows.GroupBy(a => ClassName(a.SchoolClass) ?? "No class chosen")
            .Select(g => new
            {
                className = g.Key,
                total = g.Count(),
                approved = g.Count(a => a.Status == "approved"),
                enrolled = g.Count(a => a.Status == "enrolled"),
                waitlisted = g.Count(a => a.Status == "waitlisted"),
            })
            .OrderBy(c => c.className, StringComparer.CurrentCulture)
            .ToList();
        return new
        {
            total = rows.Count,
            stages = new[] { "enquiry", "applied", "waitlisted", "approved", "enrolled", "rejected" }.Select(s => new { stage = s, count = Count(a => a.Status == s) }),
            online = Count(a => a.Source == "online"),
            office = Count(a => a.Source != "online"),
            conversionPercent = rows.Count > 0 ? Round1((double)Count(a => a.Status == "enrolled") / rows.Count * 100) : 0,
            acceptancePercent = decided > 0 ? Round1((double)Count(a => a.Status is "approved" or "enrolled") / decided * 100) : 0,
            testsTaken = scored.Count,
            averageTestPercent = scored.Count > 0
                ? Round1(scored.Sum(a => (double)a.TestMarks!.Value / (double)a.TestMaxMarks!.Value * 100) / scored.Count)
                : (double?)null,
            upcomingInterviews = Count(a => a.InterviewDate >= today && a.Status is not ("rejected" or "enrolled")),
            expiredOffers = Count(a => a.Status == "approved" && a.OfferExpiry < today),
            byClass,
        };
    }

    // ---------------------------------------------------------------- applications

    private static string? Day(DateOnly? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string StageOf(Admission a) => a.Status switch
    {
        "enrolled" => "enrolled",
        "approved" => "offer",
        "rejected" => "closed",
        "enquiry" => "enquiry",
        "draft" => "draft",
        _ => a.TestDate is not null || a.InterviewDate is not null ? "assessment" : "review",
    };

    private static string? FirstFilled(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrEmpty(v));

    private static object ShapeApplication(Admission a, bool hasPhoto)
    {
        var submitted = Day(a.EnquiryOn) ?? a.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var stage = StageOf(a);
        return new
        {
            id = a.Id,
            applicationId = $"ADM-{submitted[..4]}-{a.Id:D4}",
            applicantName = a.ApplicantName,
            className = ClassName(a.SchoolClass),
            classId = a.ClassId,
            dob = a.Dob,
            gender = a.Gender,
            guardianName = FirstFilled(a.GuardianName, a.FatherName, a.MotherName),
            guardianPhone = FirstFilled(a.GuardianPhone, a.FatherPhone, a.MotherPhone),
            submitted,
            academicYear = a.AcademicYear,
            status = a.Status,
            stage,
            stageLabel = StageLabel[stage],
            sourceLabel = SourceLabel.GetValueOrDefault(a.Source, "Other"),
            testDate = a.TestDate,
            interviewDate = a.InterviewDate,
            interviewTime = a.InterviewTime,
            interviewPanel = a.InterviewPanel,
            offerExpiry = a.OfferExpiry,
            hasPhoto,
        };
    }

    /// <summary>One page of applications for a stage (tab), a class, an academic year and free text (name, parent, phone, ADM-2026-0128 or 128).</summary>
    public async Task<object> ApplicationsAsync(IReadOnlyDictionary<string, string?> query, CancellationToken ct = default)
    {
        var tab = query.GetValueOrDefault("tab");
        if (!string.IsNullOrEmpty(tab) && tab != "all" && !Stages.Contains(tab)) throw HttpException.BadRequest("Unknown stage");
        var size = Math.Min(Math.Max(PageNumber(query.GetValueOrDefault("pageSize"), 10), 1), MaxPage);
        var page = Math.Max(PageNumber(query.GetValueOrDefault("page"), 1), 1);
        var classText = query.GetValueOrDefault("classId");
        int? classId = string.IsNullOrEmpty(classText) ? null : int.TryParse(classText, out var c) ? c : -1;
        var year = query.GetValueOrDefault("academicYear");
        var filter = new IAdmissionRepository.ApplicationFilter(
            string.IsNullOrEmpty(tab) || tab == "all" ? null : tab, classId, string.IsNullOrEmpty(year) ? null : year,
            SearchTerms(query.GetValueOrDefault("q"), AdmRef()));
        var (rows, total) = await admissions.PageApplicationsAsync(filter, (page - 1) * size, size, ct);
        var photos = await admissions.WithPhotoAsync("enquiry", rows.Select(r => r.Id).ToList(), ct);
        return new { rows = rows.Select(r => ShapeApplication(r, photos.Contains(r.Id))).ToList(), total, page, pageSize = size };
    }

    /// <summary>Tiles and the pipeline: counts per stage, applicants this week, enrolments this month.</summary>
    public async Task<object> ApplicationSummaryAsync(CancellationToken ct = default)
    {
        var now = DateTime.Now;
        var monthStart = new DateOnly(now.Year, now.Month, 1);
        return new
        {
            counts = new
            {
                all = await admissions.CountApplicationsAsync(null, null, ct),
                review = await admissions.CountApplicationsAsync("review", null, ct),
                assessment = await admissions.CountApplicationsAsync("assessment", null, ct),
                offer = await admissions.CountApplicationsAsync("offer", null, ct),
                enrolled = await admissions.CountApplicationsAsync("enrolled", null, ct),
                draft = await admissions.CountApplicationsAsync("draft", null, ct),
            },
            applicantsThisWeek = await admissions.CountApplicationsAsync(null, DateTime.UtcNow.AddDays(-7), ct),
            enrolledThisMonth = await admissions.CountEnrolledAsync(monthStart, null, ct),
        };
    }

    // ---------------------------------------------------------------- the public website form

    public async Task<List<object>> PublicClassesAsync(CancellationToken ct = default) =>
        (await admissions.ClassesAsync(ct)).Select(c => (object)new { id = c.Id, label = $"{c.Name}-{c.Section}" }).ToList();

    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;

    /// <summary>
    /// The only unauthenticated write: a family submits an enquiry from the school website. Only a fixed set of extra fields is
    /// accepted, each checked like the office form; staff review the enquiry under Admissions.
    /// </summary>
    public async Task PublicApplyAsync(AdmissionFormRequestDto form, CancellationToken ct = default)
    {
        var extra = PublicExtra.Where(k => !RequestValues.IsBlank(form, k)).ToDictionary(k => k, k => RequestValues.Trimmed(form, k));
        await CheckDetailsAsync(studentRules, form, ct, only: PublicChecked);
        static string Trim(string? s) => (s ?? "").Trim();
        if (Trim(form.ApplicantName) == "") throw HttpException.BadRequest("Applicant's name is required");
        if (Trim(form.GuardianName) == "" || Trim(form.GuardianPhone) == "") throw HttpException.BadRequest("Guardian name and phone are required");
        if (!string.IsNullOrEmpty(form.Gender) && form.Gender is not ("male" or "female" or "other")) throw HttpException.BadRequest("Unknown gender");
        if (form.ClassId is not { } classId || classId == 0) throw HttpException.BadRequest("Class applying for is required");
        if (!await admissions.ClassExistsAsync(classId, ct)) throw HttpException.BadRequest("Unknown class");

        var a = new Admission
        {
            ApplicantName = Cut(Trim(form.ApplicantName), 160),
            Dob = string.IsNullOrEmpty(form.Dob) ? null : RequestValues.DateOf(form.Dob),
            Gender = string.IsNullOrEmpty(form.Gender) ? null : form.Gender,
            GuardianName = Cut(Trim(form.GuardianName), 120),
            GuardianPhone = Cut(Trim(form.GuardianPhone), 20),
            ClassId = classId,
            AcademicYear = await admissions.CurrentAcademicYearAsync(ct),
            Remarks = string.IsNullOrEmpty(form.Remarks) ? null : Cut(form.Remarks, 255),
            Source = "online",
        };
        foreach (var (key, value) in extra) CrudService.SetValue(a, key, value);
        await EnquiryNumbers.AssignAsync(a, settings, admissions, ct);
        admissions.Add(a);
        await unitOfWork.SaveChangesAsync(ct);
    }

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex Time();

    [GeneratedRegex(@"^adm-?\d{4}-?(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex AdmRef();
}
