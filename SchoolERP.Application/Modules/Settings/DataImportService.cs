using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.HR;
using SchoolERP.Application.Modules.Students;
using SchoolERP.Contracts.DTOs.HR;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Settings;

/// <summary>
/// Bulk loading from spreadsheets (the Node app's settings/importers.js, plus the student import of data.service.js). A file is
/// read and checked row by row without writing anything; only when every row is fine is the whole file imported in one
/// transaction. A row already in the system is reported as "exists" and left alone, so a corrected file can be uploaded again.
/// </summary>
public sealed partial class DataImportService(IDataToolsRepository repo, IStudentsService students, IUnitOfWork unitOfWork) : IDataImportService
{
    private const int MaxRows = 2000;
    private const int Shown = 300;
    private const int StudentsShown = 200;

    private sealed record Col(string Key, string Label, string Example, bool Required = false, string? Help = null);

    /// <summary>A checked row: its problems, a one-line summary, whether it is already in the system, and what to save.</summary>
    private sealed record Checked(List<string> Problems, string Summary, bool Exists, object? Record);

    private sealed record Importer(
        string Key, string Label, int Order, string Link, string Note, Col[] Columns,
        Func<CancellationToken, Task<int>> Count,
        Func<CancellationToken, Task<Func<Dictionary<string, string>, Checked>>>? Prepare = null,
        Func<List<object>, CancellationToken, Task>? Save = null);

    private static string Key(string? v) => (v ?? "").Trim().ToLowerInvariant();

    private static string ClassLabel(SchoolClass c) => $"{c.Name}-{c.Section}";

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex IsoDate();

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex Spaces();

    private static DateOnly? ValidDate(string v) =>
        IsoDate().IsMatch(v) && DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private static double Number(string v) =>
        v.Trim() == "" ? 0 : double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : double.NaN;

    private IReadOnlyList<Importer>? _importers;

    private IReadOnlyList<Importer> Importers => _importers ??=
    [
        new("classes", "Classes and sections", 1, "/classes",
            "Import staff first if you want to name class teachers here; otherwise set them on the Classes page later.",
            [new("name", "Class", "5", Required: true), new("section", "Section", "A", Help: "Blank means A"),
             new("classTeacher", "Class teacher (staff no)", "STF-2026-0001")],
            ct => repo.CountAsync<SchoolClass>(ct), PrepareClassesAsync, SaveAll),

        new("subjects", "Subjects", 2, "/subjects", "The code must be unique, e.g. MATH, ENG, SCI.",
            [new("name", "Subject name", "Mathematics", Required: true), new("code", "Code", "MATH", Required: true)],
            ct => repo.CountAsync<Subject>(ct), PrepareSubjectsAsync, SaveAll),

        new("departments", "Departments", 3, "/departments", "Used when registering staff and openings.",
            [new("name", "Department", "Science", Required: true)],
            ct => repo.CountAsync<Department>(ct),
            async ct => SimpleName((await repo.AllAsync<Department>(ct)).Select(d => d.Name), 80, "Department", n => new Department { Name = n }),
            SaveAll),

        new("designations", "Designations", 4, "/designations", "Teacher, Clerk, Principal and so on.",
            [new("name", "Designation", "Teacher", Required: true)],
            ct => repo.CountAsync<Designation>(ct),
            async ct => SimpleName((await repo.AllAsync<Designation>(ct)).Select(d => d.Name), 80, "Designation", n => new Designation { Name = n }),
            SaveAll),

        new("staff", "Staff", 5, "/staff?new=1",
            "A teacher's email here must equal their login email for marks entry. Blank staff numbers are generated. Import departments first.",
            [
                new("staffNo", "Staff no", "STF-2026-0001", Help: "Blank = generated"),
                new("firstName", "First name", "Meera", Required: true),
                new("middleName", "Middle name", ""),
                new("lastName", "Last name", "Joshi", Required: true),
                new("gender", "Gender", "female", Help: "male, female or other"),
                new("dob", "Date of birth", "1988-06-14"),
                new("designation", "Designation", "Teacher"),
                new("department", "Department", "Science", Help: "Must exist"),
                new("phone", "Phone", "+919800000001"),
                new("email", "Email", "meera@school.edu.in"),
                new("joinDate", "Joining date", "2020-06-01"),
                new("qualification", "Qualification", "M.Sc, B.Ed"),
                new("experienceYears", "Years of experience", "8"),
                new("employmentType", "Employment type", "permanent", Help: "permanent, contract, part_time, visiting"),
                new("address", "Address", ""),
                new("city", "City", "Pune"),
                new("state", "State", "Maharashtra"),
                new("pincode", "PIN", "411001"),
            ],
            ct => repo.CountAsync<Staff>(ct), PrepareStaffAsync, SaveStaffAsync),

        new("curriculum", "Subjects and teachers for each class", 6, "/class-subjects",
            "Import classes, subjects and staff first. This decides who may enter marks for each subject.",
            [new("class", "Class (e.g. 5-A)", "5-A", Required: true), new("subject", "Subject (code or name)", "MATH", Required: true),
             new("teacher", "Teacher (staff no)", "STF-2026-0001")],
            ct => repo.CountAsync<ClassSubject>(ct), PrepareCurriculumAsync, SaveAll),

        new("feetypes", "Fee types", 7, "/fee-types", "Tuition, Transport, Exam fee, …",
            [new("name", "Fee type", "Tuition", Required: true), new("description", "Description", "Monthly tuition")],
            ct => repo.CountAsync<FeeType>(ct), PrepareFeeTypesAsync, SaveAll),

        new("feestructure", "Fee structure for each class", 8, "/fee-structures",
            "What every student of a class is billed. Import classes first. Amounts must be above zero.",
            [new("class", "Class (e.g. 5-A)", "5-A", Required: true), new("title", "Fee item", "Tuition 2026-27", Required: true),
             new("amount", "Amount", "12000", Required: true), new("dueDate", "Due date", "2026-07-10")],
            ct => repo.CountAsync<FeeStructure>(ct), PrepareFeeStructureAsync, SaveAll),

        new("books", "Library books", 9, "/library",
            "A new category name is created automatically. A book with an ISBN already in the library is left alone.",
            [new("title", "Title", "Wings of Fire", Required: true), new("author", "Author", "A. P. J. Abdul Kalam"),
             new("isbn", "ISBN", "9788173711466"), new("copies", "Copies", "3", Help: "Blank means 1"), new("category", "Category", "Biography")],
            ct => repo.CountAsync<Book>(ct), PrepareBooksAsync, SaveBooksAsync),

        // Students have their own rules (class lookup, registration details): see the student import below.
        new("students", "Students", 10, "/students?new=1",
            "Classes must exist first. Only admission number, first and last name are required; the template also lists the optional registration columns.",
            [
                new("admissionNo", "Admission no", "ADM-2026-0100", Required: true),
                new("firstName", "First name", "Asha", Required: true),
                new("lastName", "Last name", "Verma", Required: true),
                new("dob", "Date of birth", "2015-04-12"),
                new("gender", "Gender", "female"),
                new("guardianName", "Guardian", "Rohit Verma"),
                new("guardianPhone", "Guardian phone", "+919876543210"),
                new("class", "Class (e.g. 5-A)", "5-A"),
                new("status", "Status", "active", Help: "active or inactive"),
            ],
            ct => repo.CountAsync<Student>(ct)),
    ];

    private Importer Find(string kind) => Importers.FirstOrDefault(i => i.Key == kind) ?? throw HttpException.BadRequest("Unknown kind of data");

    /* ---------- the list, templates, preview and run ---------- */

    public async Task<List<JsonObject>> ImporterListAsync(CancellationToken ct = default)
    {
        var list = new List<JsonObject>();
        foreach (var i in Importers.OrderBy(i => i.Order))
            list.Add(new JsonObject
            {
                ["key"] = i.Key,
                ["label"] = i.Label,
                ["note"] = i.Note,
                ["link"] = i.Link,
                ["order"] = i.Order,
                ["columns"] = new JsonArray(i.Columns.Select(c =>
                {
                    var o = new JsonObject { ["key"] = c.Key, ["label"] = c.Label, ["example"] = c.Example };
                    if (c.Required) o["required"] = true;
                    if (c.Help is not null) o["help"] = c.Help;
                    return (JsonNode?)o;
                }).ToArray()),
                ["count"] = await i.Count(ct),
            });
        return list;
    }

    public string TemplateCsv(string kind)
    {
        var importer = Find(kind);
        if (importer.Key == "students") return StudentTemplate;
        return CsvText.Write(importer.Columns.Select(c => new CsvText.Column(c.Key, c.Key)).ToList(),
            [importer.Columns.ToDictionary(c => c.Key, c => (object?)c.Example)]);
    }

    private sealed record Row(int Line, Checked Check, string Status);

    /// <summary>Reads and checks a file against a generic importer.</summary>
    private static async Task<List<Row>> ReadAsync(Importer importer, string text, CancellationToken ct)
    {
        var table = CsvText.Parse(text);
        if (table.Count < 2) throw HttpException.BadRequest("The file has no data rows");
        var header = table[0].Select(h => h.Trim()).ToList();
        var missing = importer.Columns.Where(c => c.Required && !header.Contains(c.Key)).Select(c => c.Key).ToList();
        if (missing.Count > 0)
            throw HttpException.BadRequest($"Missing column(s): {string.Join(", ", missing)}. Download the template for the expected layout.");
        var unknown = header.Where(h => h != "" && importer.Columns.All(c => c.Key != h)).ToList();
        if (unknown.Count > 0) throw HttpException.BadRequest($"Unknown column(s): {string.Join(", ", unknown)}");
        if (table.Count - 1 > MaxRows) throw HttpException.BadRequest($"Import at most {MaxRows} rows at a time");

        var check = await importer.Prepare!(ct);
        return table.Skip(1).Select((cells, i) =>
        {
            var raw = importer.Columns.ToDictionary(c => c.Key, c =>
            {
                var at = header.IndexOf(c.Key);
                return at >= 0 && at < cells.Count ? cells[at].Trim() : "";
            });
            var result = check(raw);
            return new Row(i + 2, result, result.Problems.Count > 0 ? "error" : result.Exists ? "exists" : "new");
        }).ToList();
    }

    private static JsonArray Problems(IEnumerable<string> problems) => new(problems.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());

    public async Task<JsonObject> PreviewAsync(string kind, string text, CancellationToken ct = default)
    {
        var importer = Find(kind);
        if (importer.Key == "students") return await PreviewStudentsAsync(text, ct);
        var rows = await ReadAsync(importer, text, ct);
        int Count(string s) => rows.Count(r => r.Status == s);
        return new JsonObject
        {
            ["total"] = rows.Count,
            ["newCount"] = Count("new"),
            ["existingCount"] = Count("exists"),
            ["errorCount"] = Count("error"),
            ["rows"] = new JsonArray(rows.Take(Shown).Select(r => (JsonNode?)new JsonObject
            {
                ["line"] = r.Line,
                ["status"] = r.Status,
                ["problems"] = Problems(r.Check.Problems),
                ["summary"] = r.Check.Summary,
            }).ToArray()),
        };
    }

    public async Task<JsonObject> RunAsync(string kind, string text, CancellationToken ct = default)
    {
        var importer = Find(kind);
        if (importer.Key == "students") return await RunStudentsAsync(text, ct);
        var rows = await ReadAsync(importer, text, ct);
        var errors = rows.Count(r => r.Status == "error");
        if (errors > 0) throw HttpException.BadRequest($"{errors} row(s) have problems. Fix them and upload again; nothing was imported.");
        var fresh = rows.Where(r => r.Status == "new").Select(r => r.Check.Record!).ToList();
        if (fresh.Count > 0)
            await unitOfWork.InTransactionAsync(async () =>
            {
                await importer.Save!(fresh, ct);
                await unitOfWork.SaveChangesAsync(ct);
                return 0;
            }, ct);
        return new JsonObject { ["imported"] = fresh.Count, ["skipped"] = rows.Count - fresh.Count };
    }

    private Task SaveAll(List<object> records, CancellationToken ct)
    {
        foreach (var record in records) repo.Add(record);
        return Task.CompletedTask;
    }

    /* ---------- the generic importers ---------- */

    private static Func<Dictionary<string, string>, Checked> SimpleName<T>(IEnumerable<string> existing, int max, string label, Func<string, T> make)
        where T : class
    {
        var names = existing.Select(Key).ToHashSet();
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            var name = raw["name"].Trim();
            if (name == "") problems.Add($"{label} name is required");
            else if (name.Length > max) problems.Add($"{label} name is too long");
            if (!seen.Add(Key(name))) problems.Add("Repeated in this file");
            return new Checked(problems, name, names.Contains(Key(name)), make(name));
        };
    }

    private async Task<Dictionary<string, int>> ActiveStaffByNoAsync(CancellationToken ct)
    {
        var map = new Dictionary<string, int>();
        foreach (var s in (await repo.AllAsync<Staff>(ct)).Where(s => s.Status == "active")) map[Key(s.StaffNo)] = s.Id;
        return map;
    }

    private async Task<Dictionary<string, int>> ClassesByLabelAsync(CancellationToken ct)
    {
        var map = new Dictionary<string, int>();
        foreach (var c in await repo.AllAsync<SchoolClass>(ct)) map[Key(ClassLabel(c))] = c.Id;
        return map;
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareClassesAsync(CancellationToken ct)
    {
        var classes = (await repo.AllAsync<SchoolClass>(ct)).Select(c => Key(ClassLabel(c))).ToHashSet();
        var staff = await ActiveStaffByNoAsync(ct);
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            var name = raw["name"].Trim();
            var section = raw["section"].Trim() is { Length: > 0 } s ? s : "A";
            if (name == "") problems.Add("Class is required");
            else if (name.Length > 50) problems.Add("Class name is too long");
            if (section.Length > 10) problems.Add("Section is too long");
            var label = $"{name}-{section}";
            int? classTeacherId = null;
            if (raw["classTeacher"].Trim() != "")
            {
                classTeacherId = staff.TryGetValue(Key(raw["classTeacher"]), out var id) ? id : null;
                if (classTeacherId is null) problems.Add($"Staff no \"{raw["classTeacher"]}\" is not an active staff member");
            }
            if (!seen.Add(Key(label))) problems.Add("Repeated in this file");
            return new Checked(problems, label, classes.Contains(Key(label)),
                new SchoolClass { Name = name, Section = section, ClassTeacherId = classTeacherId });
        };
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareSubjectsAsync(CancellationToken ct)
    {
        var codes = (await repo.AllAsync<Subject>(ct)).Select(s => Key(s.Code)).ToHashSet();
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            var name = raw["name"].Trim();
            var code = raw["code"].Trim();
            if (name == "") problems.Add("Subject name is required");
            else if (name.Length > 80) problems.Add("Subject name is too long");
            if (code == "") problems.Add("Code is required");
            else if (code.Length > 20) problems.Add("Code is too long");
            if (!seen.Add(Key(code))) problems.Add("Code is repeated in this file");
            return new Checked(problems, $"{name} ({code})", codes.Contains(Key(code)), new Subject { Name = name, Code = code });
        };
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareStaffAsync(CancellationToken ct)
    {
        var all = await repo.AllAsync<Staff>(ct);
        var numbers = all.Select(s => Key(s.StaffNo)).ToHashSet();
        var emails = all.Where(s => !string.IsNullOrEmpty(s.Email)).Select(s => Key(s.Email)).ToHashSet();
        var departments = new Dictionary<string, int>();
        foreach (var d in await repo.AllAsync<Department>(ct)) departments[Key(d.Name)] = d.Id;
        var seenNo = new HashSet<string>();
        var seenEmail = new HashSet<string>();
        return raw =>
        {
            string? Val(string k) => raw[k] is { Length: > 0 } v ? v : null;
            var problems = new List<string>();

            // Dates and the experience are typed on the DTO, so text that does not read as one is reported here first.
            DateOnly? DateField(string k, string label)
            {
                if (Val(k) is not { } v) return null;
                if (DateOnly.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d;
                problems.Add($"{label} is invalid");
                return null;
            }
            var dob = DateField("dob", "Date of birth");
            var joinDate = DateField("joinDate", "Joining date");
            decimal? experience = null;
            if (Val("experienceYears") is { } exp)
            {
                if (decimal.TryParse(exp, NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) experience = y;
                else problems.Add("Years of experience must be between 0 and 80");
            }

            var request = new StaffRequestDto(
                StaffNo: Val("staffNo"), FirstName: Val("firstName"), LastName: Val("lastName"), Designation: Val("designation"),
                DepartmentId: null, Phone: Val("phone"), Email: Val("email"), JoinDate: joinDate, Status: "active",
                StaffCategory: null, MiddleName: Val("middleName"), Gender: Key(raw["gender"]) is { Length: > 0 } g ? g : null,
                Dob: dob, MaritalStatus: null, BloodGroup: null, NationalId: null, PanNo: null, Address: Val("address"),
                City: Val("city"), State: Val("state"), Pincode: Val("pincode"), Qualification: Val("qualification"),
                ExperienceYears: experience,
                EmploymentType: Spaces().Replace(Key(raw["employmentType"]), "_") is { Length: > 0 } t ? t : null,
                PreviousEmployer: null, EmergencyName: null, EmergencyPhone: null, BankName: null, BankAccountNo: null, Ifsc: null,
                Remarks: null);
            problems.AddRange(StaffService.Problems(request));

            int? departmentId = null;
            if (Val("department") is { } dept)
            {
                departmentId = departments.TryGetValue(Key(dept), out var id) ? id : null;
                if (departmentId is null) problems.Add($"Department \"{dept}\" does not exist: import departments first");
            }
            foreach (var (k, seen, label) in new[] { ("staffNo", seenNo, "Staff no"), ("email", seenEmail, "Email") })
                if (Val(k) is { } v && !seen.Add(Key(v))) problems.Add($"{label} is repeated in this file");

            var exists = (Val("staffNo") is { } no && numbers.Contains(Key(no))) || (Val("email") is { } em && emails.Contains(Key(em)));
            var staff = new Staff
            {
                StaffNo = request.StaffNo ?? "",
                FirstName = request.FirstName ?? "",
                MiddleName = request.MiddleName,
                LastName = request.LastName ?? "",
                Gender = request.Gender,
                Dob = dob,
                Designation = request.Designation,
                DepartmentId = departmentId,
                Phone = request.Phone,
                Email = request.Email,
                JoinDate = joinDate,
                Qualification = request.Qualification,
                ExperienceYears = experience,
                EmploymentType = request.EmploymentType,
                Address = request.Address,
                City = request.City,
                State = request.State,
                Pincode = request.Pincode,
                Status = "active",
            };
            var summary = $"{raw["firstName"]} {raw["lastName"]}{(Val("designation") is { } des ? $" ({des})" : "")}";
            return new Checked(problems, summary, exists, staff);
        };
    }

    /// <summary>Gives every staff member without a number the next free STF-YYYY-NNNN, then adds them.</summary>
    private async Task SaveStaffAsync(List<object> records, CancellationToken ct)
    {
        var taken = (await repo.AllStaffNosAsync(ct)).Select(Key).ToHashSet();
        var n = await repo.MaxStaffIdAsync(ct) + 1;
        var year = DateTime.Now.Year;
        foreach (var staff in records.Cast<Staff>())
        {
            if (staff.StaffNo == "")
            {
                string candidate;
                do candidate = $"STF-{year}-{n++:0000}";
                while (taken.Contains(Key(candidate)));
                staff.StaffNo = candidate;
            }
            taken.Add(Key(staff.StaffNo));
            repo.Add(staff);
        }
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareCurriculumAsync(CancellationToken ct)
    {
        var classes = await ClassesByLabelAsync(ct);
        var subjects = new Dictionary<string, int>();
        foreach (var s in await repo.AllAsync<Subject>(ct))
        {
            subjects.TryAdd(Key(s.Code), s.Id);
            subjects.TryAdd(Key(s.Name), s.Id);
        }
        var staff = await ActiveStaffByNoAsync(ct);
        var pairs = (await repo.AllAsync<ClassSubject>(ct)).Select(p => $"{p.ClassId}:{p.SubjectId}").ToHashSet();
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            int? classId = classes.TryGetValue(Key(raw["class"]), out var c) ? c : null;
            int? subjectId = subjects.TryGetValue(Key(raw["subject"]), out var s) ? s : null;
            if (classId is null) problems.Add($"Class \"{raw["class"]}\" does not exist (write it like 5-A)");
            if (subjectId is null) problems.Add($"Subject \"{raw["subject"]}\" does not exist");
            int? staffId = null;
            var teacher = raw["teacher"].Trim();
            if (teacher != "")
            {
                staffId = staff.TryGetValue(Key(teacher), out var t) ? t : null;
                if (staffId is null) problems.Add($"Staff no \"{raw["teacher"]}\" is not an active staff member");
            }
            var pair = $"{classId}:{subjectId}";
            if (classId is not null && subjectId is not null && !seen.Add(pair))
                problems.Add("This class and subject are repeated in this file");
            return new Checked(problems, $"{raw["class"]} · {raw["subject"]}{(teacher != "" ? $" · {raw["teacher"]}" : "")}",
                pairs.Contains(pair),
                classId is { } ci && subjectId is { } si ? new ClassSubject { ClassId = ci, SubjectId = si, StaffId = staffId } : null);
        };
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareFeeTypesAsync(CancellationToken ct)
    {
        var simple = SimpleName((await repo.AllAsync<FeeType>(ct)).Select(f => f.Name), 80, "Fee type", n => new FeeType { Name = n });
        return raw =>
        {
            var result = simple(raw);
            var description = raw["description"].Trim();
            if (description.Length > 255) result.Problems.Add("Description is too long");
            ((FeeType)result.Record!).Description = description == "" ? null : description;
            return result;
        };
    }

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareFeeStructureAsync(CancellationToken ct)
    {
        var classes = await ClassesByLabelAsync(ct);
        var items = (await repo.AllAsync<FeeStructure>(ct)).Select(f => $"{f.ClassId}:{Key(f.Title)}").ToHashSet();
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            int? classId = classes.TryGetValue(Key(raw["class"]), out var c) ? c : null;
            if (classId is null) problems.Add($"Class \"{raw["class"]}\" does not exist (write it like 5-A)");
            var title = raw["title"].Trim();
            if (title == "") problems.Add("Fee item is required");
            else if (title.Length > 120) problems.Add("Fee item is too long");
            var amount = Number(raw["amount"]);
            if (!(amount > 0) || !double.IsFinite(amount)) problems.Add("Amount must be a number above zero");
            var due = raw["dueDate"].Trim();
            DateOnly? dueDate = null;
            if (due != "" && (dueDate = ValidDate(due)) is null) problems.Add("Due date must look like 2026-07-10");
            var id = $"{classId}:{Key(title)}";
            if (classId is not null && title != "" && !seen.Add(id)) problems.Add("This class and fee item are repeated in this file");
            return new Checked(problems, $"{raw["class"]} · {title} · {raw["amount"]}", items.Contains(id),
                problems.Count == 0 ? new FeeStructure { ClassId = classId!.Value, Title = title, Amount = (decimal)amount, DueDate = dueDate } : null);
        };
    }

    private sealed record BookRecord(Book Book, string? Category);

    private async Task<Func<Dictionary<string, string>, Checked>> PrepareBooksAsync(CancellationToken ct)
    {
        var books = await repo.AllAsync<Book>(ct);
        var isbns = books.Where(b => !string.IsNullOrEmpty(b.Isbn)).Select(b => Key(b.Isbn)).ToHashSet();
        var titles = books.Select(b => $"{Key(b.Title)}|{Key(b.Author)}").ToHashSet();
        var seen = new HashSet<string>();
        return raw =>
        {
            var problems = new List<string>();
            var title = raw["title"].Trim();
            var author = raw["author"].Trim();
            var isbn = raw["isbn"].Trim();
            if (title == "") problems.Add("Title is required");
            else if (title.Length > 200) problems.Add("Title is too long");
            if (author.Length > 120) problems.Add("Author is too long");
            if (isbn.Length > 30) problems.Add("ISBN is too long");
            var copies = raw["copies"].Trim() == "" ? 1 : Number(raw["copies"]);
            var wholeCopies = double.IsFinite(copies) && copies == Math.Floor(copies) && copies is >= 0 and <= int.MaxValue;
            if (!wholeCopies) problems.Add("Copies must be a whole number");
            var id = isbn != "" ? $"i:{Key(isbn)}" : $"t:{Key(title)}|{Key(author)}";
            if (!seen.Add(id)) problems.Add(isbn != "" ? "ISBN is repeated in this file" : "This book is repeated in this file");
            var exists = isbn != "" ? isbns.Contains(Key(isbn)) : titles.Contains($"{Key(title)}|{Key(author)}");
            var count = wholeCopies ? (int)copies : 0;
            var book = new Book { Title = title, Author = author == "" ? null : author, Isbn = isbn == "" ? null : isbn, Copies = count, Available = count };
            var category = raw["category"].Trim();
            return new Checked(problems, $"{title}{(author != "" ? $" — {author}" : "")} × {JsValuesText(copies)}", exists,
                new BookRecord(book, category == "" ? null : category));
        };
    }

    private static string JsValuesText(double d) =>
        double.IsNaN(d) ? "NaN" : d == Math.Floor(d) && Math.Abs(d) < 1e21 ? d.ToString("0", CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Adds the books, creating each category name that does not exist yet (once).</summary>
    private async Task SaveBooksAsync(List<object> records, CancellationToken ct)
    {
        var categories = new Dictionary<string, LibraryCategory>();
        foreach (var c in await repo.AllAsync<LibraryCategory>(ct)) categories.TryAdd(Key(c.Name), c);
        foreach (var (book, category) in records.Cast<BookRecord>())
        {
            if (category is not null)
            {
                if (!categories.TryGetValue(Key(category), out var found))
                {
                    found = new LibraryCategory { Name = category };
                    repo.Add(found);
                    categories[Key(category)] = found;
                }
                if (found.Id != 0) book.CategoryId = found.Id;
                else book.LibraryCategory = found;
            }
            repo.Add(book);
        }
    }

    /* ---------- students ---------- */

    private static readonly string[] StudentHeaders =
        ["admissionNo", "firstName", "lastName", "dob", "gender", "guardianName", "guardianPhone", "class", "status",
         .. StudentFields.Details.Select(f => f.Key)];

    private static readonly string StudentTemplate = CsvText.Write(
        StudentHeaders.Select(h => new CsvText.Column(h, h)).ToList(),
        [new Dictionary<string, object?>
        {
            ["admissionNo"] = "ADM-2026-0100", ["firstName"] = "Asha", ["lastName"] = "Verma", ["dob"] = "2015-04-12",
            ["gender"] = "female", ["guardianName"] = "Rohit Verma", ["guardianPhone"] = "+919876543210", ["class"] = "5-A",
            ["status"] = "active",
        }]);

    private static readonly Dictionary<string, PropertyInfo> StudentProperties = StudentFields.Details.ToDictionary(
        f => f.Key, f => typeof(Student).GetProperty(char.ToUpperInvariant(f.Key[0]) + f.Key[1..])!);

    private sealed record StudentRow(int Line, List<string> Problems, Student Student, string ClassName);

    /// <summary>Checks every row without writing anything (data.service.js checkStudentCsv).</summary>
    private async Task<List<StudentRow>> CheckStudentsAsync(string text, CancellationToken ct)
    {
        var table = CsvText.Parse(text);
        if (table.Count < 2) throw HttpException.BadRequest("The file has no student rows");
        var header = table[0].Select(h => h.Trim()).ToList();
        var missing = new[] { "admissionNo", "firstName", "lastName" }.Where(h => !header.Contains(h)).ToList();
        if (missing.Count > 0)
            throw HttpException.BadRequest($"Missing column(s): {string.Join(", ", missing)}. Download the template for the expected layout.");
        var unknown = header.Where(h => h != "" && !StudentHeaders.Contains(h)).ToList();
        if (unknown.Count > 0) throw HttpException.BadRequest($"Unknown column(s): {string.Join(", ", unknown)}");
        if (table.Count - 1 > MaxRows) throw HttpException.BadRequest($"Import at most {MaxRows} students at a time");

        var classes = await repo.AllAsync<SchoolClass>(ct);
        var classByLabel = new Dictionary<string, SchoolClass>();
        foreach (var c in classes) classByLabel.TryAdd(ClassLabel(c).ToLowerInvariant(), c);
        var existing = (await repo.StudentAdmissionNosAsync(ct)).Select(n => n.ToLowerInvariant()).ToHashSet();
        var seen = new HashSet<string>();
        var today = Clock.Today();

        var rows = new List<StudentRow>();
        foreach (var (cells, index) in table.Skip(1).Select((c, i) => (c, i)))
        {
            var raw = new Dictionary<string, string>();
            for (var i = 0; i < header.Count; i++) raw[header[i]] = (i < cells.Count ? cells[i] : "").Trim();
            string Raw(string k) => raw.GetValueOrDefault(k) ?? "";

            var problems = new List<string>();
            var admissionNo = Raw("admissionNo");
            if (admissionNo == "") problems.Add("Admission no is required");
            else if (admissionNo.Length > 30) problems.Add("Admission no is too long");
            else if (existing.Contains(admissionNo.ToLowerInvariant())) problems.Add("Admission no already exists");
            else if (seen.Contains(admissionNo.ToLowerInvariant())) problems.Add("Admission no is repeated in this file");
            seen.Add(admissionNo.ToLowerInvariant());
            if (Raw("firstName") == "") problems.Add("First name is required");
            if (Raw("lastName") == "") problems.Add("Last name is required");
            DateOnly? dob = null;
            if (Raw("dob") != "")
            {
                dob = ValidDate(Raw("dob"));
                if (dob is null) problems.Add("Date of birth must look like 2015-04-12");
                else if (dob > today) problems.Add("Date of birth is in the future");
            }
            if (Raw("gender") != "" && Raw("gender").ToLowerInvariant() is not ("male" or "female" or "other"))
                problems.Add("Gender must be male, female or other");
            if (Raw("status") != "" && Raw("status").ToLowerInvariant() is not ("active" or "inactive"))
                problems.Add("Status must be active or inactive");
            if (Raw("guardianPhone") != "" && !Phone().IsMatch(Raw("guardianPhone"))) problems.Add("Guardian phone is invalid");
            SchoolClass? cls = null;
            if (Raw("class") != "")
            {
                cls = classByLabel.GetValueOrDefault(Raw("class").ToLowerInvariant());
                if (cls is null) problems.Add($"Class \"{Raw("class")}\" does not exist (use the form 5-A)");
            }

            // The registration details follow the same rules as the student form.
            var details = StudentFields.Details.Where(f => header.Contains(f.Key))
                .ToDictionary(f => f.Key, f => Raw(f.Key) is { Length: > 0 } v ? v : null);
            problems.AddRange(await students.ValidateDetailsAsync(k => details.GetValueOrDefault(k), ct));

            var student = new Student
            {
                AdmissionNo = admissionNo,
                FirstName = Raw("firstName"),
                LastName = Raw("lastName"),
                Dob = dob,
                Gender = Raw("gender") is { Length: > 0 } g ? g.ToLowerInvariant() : null,
                GuardianName = Raw("guardianName") is { Length: > 0 } gn ? gn : null,
                GuardianPhone = Raw("guardianPhone") is { Length: > 0 } gp ? gp : null,
                ClassId = cls?.Id,
                Status = Raw("status") is { Length: > 0 } st ? st.ToLowerInvariant() : "active",
            };
            if (problems.Count == 0)
                foreach (var (key, value) in details)
                    if (value is not null) StudentProperties[key].SetValue(student, Typed(value, StudentProperties[key].PropertyType));

            rows.Add(new StudentRow(index + 2, problems, student, cls is null ? "" : ClassLabel(cls)));
        }
        return rows;
    }

    /// <summary>A checked detail as its column's type (text, a YYYY-MM-DD date, or a number).</summary>
    private static object? Typed(string value, Type type) =>
        (Nullable.GetUnderlyingType(type) ?? type) switch
        {
            var t when t == typeof(DateOnly) => DateOnly.Parse(value, CultureInfo.InvariantCulture),
            var t when t == typeof(decimal) => decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture),
            _ => value,
        };

    private async Task<JsonObject> PreviewStudentsAsync(string text, CancellationToken ct)
    {
        var rows = await CheckStudentsAsync(text, ct);
        var errors = rows.Count(r => r.Problems.Count > 0);
        return new JsonObject
        {
            ["total"] = rows.Count,
            ["errorCount"] = errors,
            ["existingCount"] = 0,
            ["newCount"] = rows.Count - errors,
            ["rows"] = new JsonArray(rows.Take(StudentsShown).Select(r => (JsonNode?)new JsonObject
            {
                ["line"] = r.Line,
                ["status"] = r.Problems.Count > 0 ? "error" : "new",
                ["problems"] = Problems(r.Problems),
                ["summary"] = $"{r.Student.AdmissionNo} · {r.Student.FirstName} {r.Student.LastName}{(r.ClassName != "" ? $" · {r.ClassName}" : "")}",
            }).ToArray()),
        };
    }

    /// <summary>Imports all rows or none. Imported students are not billed any fees: bill them from Fees or Fee Groups.</summary>
    private async Task<JsonObject> RunStudentsAsync(string text, CancellationToken ct)
    {
        var rows = await CheckStudentsAsync(text, ct);
        var errors = rows.Count(r => r.Problems.Count > 0);
        if (errors > 0) throw HttpException.BadRequest($"{errors} row(s) have problems. Fix them and upload again; nothing was imported.");
        await unitOfWork.InTransactionAsync(async () =>
        {
            repo.AddRange(rows.Select(r => r.Student));
            return await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return new JsonObject { ["imported"] = rows.Count, ["skipped"] = 0 };
    }
}
