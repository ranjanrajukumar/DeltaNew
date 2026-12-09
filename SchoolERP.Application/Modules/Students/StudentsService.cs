using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Modules.Academics;
using SchoolERP.Application.Modules.Admissions;
using SchoolERP.Application.Modules.Boards;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;
using SchoolERP.Contracts.DTOs.Students;

namespace SchoolERP.Application.Modules.Students;

/// <summary>Students (the Node app's academics/students.routes.js, students.service.js and students.validation.js).</summary>
public sealed partial class StudentsService(
    IStudentRepository students,
    IAdmissionRepository admissions,
    IStudentQueryRepository studentQueries,
    IUserRepository users,
    IFeeRepository fees,
    IUnitOfWork unitOfWork,
    ISettingsReader settings,
    IRecordExtras extras,
    IBoardService boards,
    IFeeBilling feeBilling,
    ISubjectMapService subjectMap,
    IFileStorage files) : IStudentsService
{
    private const int MaxPageSize = 100;
    private static readonly string[] Genders = ["male", "female", "other"];
    private static readonly string[] Statuses = ["active", "inactive"];
    private static readonly string[] RegistrationStatuses = ["complete", "pending", "under_review"];
    private static readonly string[] Sources = ["online", "office", "phone", "referral", "social", "other"];

    /// <summary>The photo and signature kinds stored per student; removed with the student.</summary>
    public static readonly string[] PhotoEntities =
        ["student", "student_sign", "father_photo", "father_sign", "mother_photo", "mother_sign", "student_thumb"];

    public sealed record ListQuery(
        string? Q, string? ClassId, string? Status, string? RegistrationStatus, string? Grade, string? Section, string? Page, string? PageSize);

    // ---------- validation ----------

    /// <summary>Problems with a student request; empty when valid. <paramref name="partial"/> skips the required checks.</summary>
    public Task<List<string>> ValidateAsync(StudentRequestDto request, bool partial, bool admissionNoAuto = false, CancellationToken ct = default) =>
        ValidateValuesAsync(key => RequestValues.Of(request, key), partial, admissionNoAuto, ct);

    /// <summary>The registration details of another form (an admission or enquiry), read by name; nothing is required.</summary>
    public Task<List<string>> ValidateDetailsAsync(Func<string, object?> valueOf, CancellationToken ct = default) =>
        ValidateValuesAsync(valueOf, partial: true, admissionNoAuto: false, ct);

    /// <summary>The student rules over values read by their JSON name (null = not sent; text, typed numbers and dates all work).</summary>
    private async Task<List<string>> ValidateValuesAsync(Func<string, object?> valueOf, bool partial, bool admissionNoAuto, CancellationToken ct)
    {
        string? Str(string key) => RequestValues.TextOf(valueOf(key));
        bool IsBlank(string key) => string.IsNullOrEmpty(Str(key));

        var errors = new List<string>();
        foreach (var (field, label) in new[] { ("admissionNo", "Admission no"), ("firstName", "First name"), ("lastName", "Last name") })
        {
            if (partial) continue;
            if (field == "admissionNo" && admissionNoAuto && IsBlank(field)) continue; // generated
            if (IsBlank(field) || Str(field)!.Trim() == "") errors.Add($"{label} is required");
        }

        if (!IsBlank("gender") && !Genders.Contains(Str("gender"))) errors.Add("Gender is invalid");
        if (!IsBlank("status") && !Statuses.Contains(Str("status"))) errors.Add("Status is invalid");
        if (!IsBlank("registrationStatus") && !RegistrationStatuses.Contains(Str("registrationStatus")))
            errors.Add("Registration status must be complete, pending or under_review");

        if (!IsBlank("dob"))
        {
            var dob = RequestValues.DateOf(valueOf("dob"));
            if (dob is null) errors.Add("Date of birth is invalid");
            else if (dob > Clock.Today()) errors.Add("Date of birth cannot be in the future");
        }
        if (!IsBlank("guardianPhone") && !Phone().IsMatch(Str("guardianPhone")!)) errors.Add("Guardian phone is invalid");

        if (!IsBlank("classId"))
        {
            var n = RequestValues.NumberOf(valueOf("classId"));
            int? classId = n is { } d && d == Math.Floor(d) && d is >= int.MinValue and <= int.MaxValue ? (int)d : null;
            if (classId is null || !await students.ClassExistsAsync(classId.Value, ct)) errors.Add("Class does not exist");
        }

        // registration details: lengths first (a clear message rather than a database error), then formats
        foreach (var f in StudentFields.Details)
            if (f.Max > 0 && !IsBlank(f.Key) && Str(f.Key)!.Length > f.Max)
                errors.Add($"{f.Label} must be {f.Max} characters or fewer");
        foreach (var (key, label) in new[] { ("email", "Student email"), ("guardianEmail", "Guardian email") })
            if (!IsBlank(key) && !Email().IsMatch(Str(key)!)) errors.Add($"{label} is invalid");
        foreach (var (key, label) in new[] { ("phone", "Student phone"), ("fatherPhone", "Father's phone"), ("motherPhone", "Mother's phone"), ("secondaryGuardianPhone", "Secondary contact") })
            if (!IsBlank(key) && !Phone().IsMatch(Str(key)!)) errors.Add($"{label} is invalid");
        if (!IsBlank("pincode") && !Pincode().IsMatch(Str("pincode")!)) errors.Add("PIN / postal code is invalid");
        if (!IsBlank("nationalId") && !NationalId().IsMatch(Str("nationalId")!))
            errors.Add("Aadhaar / national ID must be 4 to 20 letters, digits or dashes");
        if (!IsBlank("admissionDate"))
        {
            var d = RequestValues.DateOf(valueOf("admissionDate"));
            if (d is null) errors.Add("Date of admission is invalid");
            else if (d > Clock.Today()) errors.Add("Date of admission cannot be in the future");
        }
        if (!IsBlank("previousPercent") && !(RequestValues.NumberOf(valueOf("previousPercent")) is { } p && p >= 0 && p <= 100))
            errors.Add("Last result must be between 0 and 100");
        return errors;
    }

    // ---------- shaping ----------

    private static string Day(DateOnly? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    /// <summary>The student's columns plus the class as a "Class-Section" label, the class teacher, and the display ids.</summary>
    private static JsonObject Shape(Student student)
    {
        var cls = student.SchoolClass;
        student.SchoolClass = null;
        var json = JsonDefaults.ToJsonObject(student);
        student.SchoolClass = cls;
        var registrationDate = Day(student.AdmissionDate) is { Length: > 0 } a ? a : student.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var year = registrationDate.Length >= 4 ? registrationDate[..4] : DateTime.Now.Year.ToString(CultureInfo.InvariantCulture);
        var number = student.Id.ToString(CultureInfo.InvariantCulture).PadLeft(4, '0');
        json["className"] = cls is null ? null : $"{cls.Name}-{cls.Section}";
        json["classTeacherName"] = cls?.ClassTeacher is { } t ? $"{t.FirstName} {t.LastName}" : null;
        json["classTeacherPhone"] = cls?.ClassTeacher?.Phone;
        json["studentId"] = $"STU-{year}-{number}";
        json["registrationId"] = $"REG-{year}-{number}";
        json["registrationDate"] = registrationDate;
        return json;
    }

    // ---------- reads ----------

    /// <summary>
    /// Students, newest first. Filters: q (name, admission no, roll no, phones, STU-/REG- ids), classId, status, registrationStatus,
    /// grade (class name), section. Without page the full list is returned (used by dropdowns); with page, { rows, total, page, pageSize }.
    /// </summary>
    public async Task<object> ListAsync(ListQuery query, CancellationToken ct = default)
    {
        int? classId = null;
        if (!string.IsNullOrEmpty(query.ClassId)) classId = int.TryParse(query.ClassId, out var c) ? c : -1;
        string? like = null;
        int? byId = null;
        if (!string.IsNullOrEmpty(query.Q))
        {
            like = $"%{query.Q}%";
            var idMatch = DisplayId().Match(query.Q.Trim());
            byId = idMatch.Success ? int.Parse(idMatch.Groups[1].Value, CultureInfo.InvariantCulture) : null;
        }
        var filter = new IStudentRepository.ListFilter(
            NullIfEmpty(query.Grade), NullIfEmpty(query.Section), NullIfEmpty(query.RegistrationStatus), classId, NullIfEmpty(query.Status), like, byId);

        if (string.IsNullOrEmpty(query.Page))
        {
            var all = await students.ListWithClassAsync(filter, ct);
            var withPhoto = await students.WithPhotoAsync(all.Select(s => s.Id).ToList(), ct);
            return await ShapeRowsAsync(all, withPhoto, ct);
        }

        var size = Math.Clamp(int.TryParse(query.PageSize, out var ps) && ps != 0 ? ps : 10, 1, MaxPageSize);
        var current = Math.Max(int.TryParse(query.Page, out var pg) && pg != 0 ? pg : 1, 1);
        var total = await students.CountAsync(filter, ct);
        var rows = await students.PageWithClassAsync(filter, (current - 1) * size, size, ct);
        var photos = await students.WithPhotoAsync(rows.Select(s => s.Id).ToList(), ct);
        return new
        {
            rows = await ShapeRowsAsync(rows, photos, ct),
            total,
            page = current,
            pageSize = size,
        };
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static JsonObject WithPhotoFlag(JsonObject json, bool hasPhoto)
    {
        json["hasPhoto"] = hasPhoto;
        return json;
    }

    private async Task<List<JsonObject>> ShapeRowsAsync(IReadOnlyList<Student> rows, HashSet<int> photos, CancellationToken ct)
    {
        var linked = await admissions.AdmissionsForStudentsAsync(rows.Select(s => s.Id).ToList(), ct);
        var byStudent = linked.GroupBy(a => a.StudentId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.Id).First());
        return rows.Select(student =>
        {
            var json = WithPhotoFlag(Shape(student), photos.Contains(student.Id));
            byStudent.TryGetValue(student.Id, out var admission);
            json["admissionId"] = admission is null ? null : JsonValue.Create(admission.Id);
            json["admissionStatus"] = admission?.Status;
            json["transferredToAdmission"] = admission is not null && admission.Status != "enquiry";
            return json;
        }).ToList();
    }

    public async Task<JsonObject?> GetAsync(int id, CancellationToken ct = default)
    {
        var student = await students.GetWithClassAsync(id, ct);
        if (student is null) return null;
        var json = Shape(student);
        foreach (var (key, value) in await extras.LoadAsync("student", student.Id, ct)) json[key] = value?.DeepClone();
        return json;
    }

    // ---------- writes ----------

    /// <summary>The personal, parent, contact, address, qualification and official details the registration form sends, checked and cleaned.</summary>
    private static JsonObject ExtrasOf(StudentRequestDto request)
    {
        var (data, error) = EnquiryFields.Clean(request);
        if (error is not null) throw HttpException.BadRequest(error);
        var result = new JsonObject();
        foreach (var (key, value) in data)
            if (EnquiryFields.StudentExtraKeys.Contains(key)) result[key] = value?.DeepClone();
        if (request.Source is not null)
        {
            var source = request.Source.Trim();
            if (source != "" && !Sources.Contains(source)) throw HttpException.BadRequest("Source is invalid");
            result["source"] = source == "" ? null : source;
        }
        if (request.ReferredBy is not null)
        {
            var referredBy = request.ReferredBy.Trim();
            if (referredBy.Length > 100) throw HttpException.BadRequest("Referenced by must be 100 characters or fewer");
            result["referredBy"] = referredBy == "" ? null : referredBy;
        }
        return result;
    }

    private static readonly Dictionary<string, PropertyInfo> Properties = StudentFields.Writable.ToDictionary(
        key => key,
        key => typeof(Student).GetProperty(char.ToUpperInvariant(key[0]) + key[1..]) ?? throw new InvalidOperationException($"Student has no {key}"));

    /// <summary>Copies the whitelisted fields that were sent; '' becomes NULL so optional columns are cleared.</summary>
    private static void Apply(StudentRequestDto request, Student student)
    {
        foreach (var key in StudentFields.Writable)
        {
            var sent = RequestValues.Of(request, key);
            if (sent is null) continue;
            var text = RequestValues.TextOf(sent)!;
            if (key == "registrationStatus" && text == "") continue; // never blank: the column has a default
            var prop = Properties[key];
            var type = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            if (text == "")
            {
                prop.SetValue(student, null);
                continue;
            }
            object? value = type == typeof(string) ? text
                : type == typeof(int) ? RequestValues.NumberOf(sent) is { } n && n == Math.Floor(n) ? (int?)n : null
                : type == typeof(decimal) ? (decimal?)RequestValues.NumberOf(sent)
                : type == typeof(DateOnly) ? RequestValues.DateOf(sent)
                : throw new InvalidOperationException($"Unhandled type for {key}");
            prop.SetValue(student, value);
        }
    }

    private async Task<string> NextAdmissionNoAsync(CancellationToken ct)
    {
        var formula = await settings.GetStringAsync("numbering.admission", ct);
        return await Numbering.NextAsync(
            formula,
            async () => await students.MaxIdAsync(ct),
            async candidate => await students.AdmissionNoExistsAsync(candidate, ct));
    }

    /// <summary>A student with the same name and date of birth is almost always a double entry.</summary>
    private async Task<Student?> FindDuplicateAsync(StudentRequestDto request, CancellationToken ct)
    {
        if (request.Dob is not { } dob || string.IsNullOrEmpty(request.FirstName) || string.IsNullOrEmpty(request.LastName)) return null;
        return await students.FindByNameAndDobAsync(request.FirstName.Trim(), request.LastName.Trim(), dob, ct);
    }

    /// <summary>
    /// Registers a student. With billFees the class's fee structure is billed in the same transaction, so a student is never
    /// left registered but half billed. Returns { id, admissionNo, feesBilled }.
    /// </summary>
    public async Task<object> CreateAsync(StudentRequestDto request, CancellationToken ct = default)
    {
        if (request.AllowDuplicate != true && await FindDuplicateAsync(request, ct) is { } twin)
            throw HttpException.Conflict(
                $"A student with the same name and date of birth already exists ({twin.AdmissionNo}). Save again to register them anyway.");

        return await unitOfWork.InTransactionAsync<object>(async () =>
        {
            var extraValues = ExtrasOf(request);
            var student = new Student();
            Apply(request, student);
            if (string.IsNullOrEmpty(student.AdmissionNo)) student.AdmissionNo = await NextAdmissionNoAsync(ct);
            students.Add(student);
            await unitOfWork.SaveChangesAsync(ct);
            await extras.SaveAsync("student", student.Id, extraValues, ct);
            var feesBilled = 0;
            if (request.BillFees == true && student.ClassId is { } classId)
            {
                var items = await fees.StructureOfClassAsync(classId, ct);
                foreach (var item in items) await feeBilling.BillStudentsAsync([student.Id], item.Title, item.Amount, item.DueDate, ct);
                feesBilled = items.Count;
            }
            return new { id = student.Id, admissionNo = student.AdmissionNo, feesBilled };
        }, ct);
    }

    /// <summary>Returns false when the student does not exist.</summary>
    public async Task<bool> UpdateAsync(int id, StudentRequestDto request, CancellationToken ct = default)
    {
        var student = await students.FindAsync(id, ct);
        if (student is null) return false;
        var before = student.ClassId;
        var extraValues = ExtrasOf(request);
        if (request.ClassId is { } next && before is not null && next != before)
            await boards.AssertSameBoardAsync(before, next, request.AllowCrossBoard == true, ct);
        Apply(request, student);
        await unitOfWork.SaveChangesAsync(ct);
        await extras.SaveAsync("student", student.Id, extraValues, ct);
        if (student.ClassId != before) await subjectMap.PruneElectivesAsync([student.Id], ct);
        return true;
    }

    /// <summary>Soft-deletes a student with their records, files, login and photos. Returns false when the student does not exist.</summary>
    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        if (await students.HasDocumentRequestsAsync(id, ct))
            throw HttpException.Conflict("This student has certificate requests on record. Mark the student inactive instead of deleting.");
        var stored = await students.StoredFileNamesAsync(id, ct);
        var login = await students.LoginOfAsync(id, ct);
        var student = await students.FindAsync(id, ct);
        if (student is not null)
        {
            students.Remove(student);
            await unitOfWork.SaveChangesAsync(ct);
            await files.RemoveAsync(stored, ct);
            // an applicant who was enrolled as this student goes back to holding an offer, so nothing points at a student that is gone
            var enrolled = await students.EnrolledAdmissionsAsync(id, ct);
            foreach (var a in enrolled) (a.Status, a.StudentId, a.EnrolledOn) = ("approved", null, null);
            await unitOfWork.SaveChangesAsync(ct);
        }
        if (login is not null && await users.FindAsync(login.UserId, ct) is { } user)
        {
            users.Remove(user);
            await unitOfWork.SaveChangesAsync(ct);
        }
        if (student is null) return false;
        var photos = await students.PhotosAsync(id, PhotoEntities, ct);
        students.RemovePhotos(photos);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    // ---------- summaries ----------

    /// <summary>Tiles for the Registrations page: how many registrations are complete and how many still need review.</summary>
    public async Task<object> RegistrationSummaryAsync(CancellationToken ct = default)
    {
        var (total, complete) = await studentQueries.RegistrationSummaryAsync(ct);
        return new { total, complete, pending = total - complete };
    }

    /// <summary>Tiles for the Students page. Pending enrollment = applicants who have an offer but are not yet students.</summary>
    public async Task<object> SummaryAsync(CancellationToken ct = default)
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Local).ToUniversalTime();
        var (total, active, addedThisMonth, pendingEnrollment, classes) = await studentQueries.SummaryAsync(monthStart, ct);
        return new { total, active, inactive = total - active, addedThisMonth, pendingEnrollment, classes };
    }

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex Email();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 -]{2,11}$")]
    private static partial Regex Pincode();

    [GeneratedRegex(@"^[A-Za-z0-9-]{4,20}$")]
    private static partial Regex NationalId();

    [GeneratedRegex(@"^(?:stu|reg)-?\d{4}-?(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex DisplayId();
}
