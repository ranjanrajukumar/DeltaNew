using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Boards;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Boards;

/// <summary>Boards, affiliation records and board registration (the Node app's boards.routes.js and boardRegistration.routes.js).</summary>
public sealed class BoardAdminService(
    IBoardAdminRepository repository, IBoardService boards, ICurrentUser user, IUnitOfWork unitOfWork) : IBoardAdminService
{
    private static readonly string[] AffiliationStatuses = ["unverified", "verified", "lapsed"];
    private static readonly string[] RegistrationStatuses = ["pending", "submitted", "registered"];

    /// <summary>Affiliation shown as it stands today: a 'verified' record that has run out is reported as lapsed.</summary>
    private static string Standing(BoardAffiliation? a)
    {
        if (a is null) return "unverified";
        if (a.Status == "verified" && a.ValidTo is { } to && to < Clock.Today()) return "lapsed";
        return a.Status;
    }

    public async Task<List<JsonObject>> ListAsync(CancellationToken ct = default)
    {
        var list = await repository.BoardsAsync(ct);
        var affiliations = await repository.ListOrderedByAsync(a => a.Id, ct);
        var classes = await repository.ClassBoardsAsync(ct);
        return list.Select(b =>
        {
            var mine = affiliations.Where(a => a.BoardId == b.Id).ToList();
            var wholeSchool = mine.FirstOrDefault(a => a.BranchId is null or 0);
            var rows = new JsonArray();
            foreach (var a in mine)
            {
                var o = JsonDefaults.ToJsonObject(a);
                o["standing"] = Standing(a);
                rows.Add(o);
            }
            return new JsonObject
            {
                ["id"] = b.Id,
                ["code"] = b.Code,
                ["name"] = b.Name,
                ["isEnabled"] = b.IsEnabled,
                ["classes"] = classes.Count(c => c.BoardId == b.Id),
                ["affiliation"] = Standing(wholeSchool),
                ["affiliations"] = rows,
            };
        }).ToList();
    }

    public async Task<List<JsonObject>> AnalyticsAsync(CancellationToken ct = default)
    {
        var list = await repository.BoardsAsync(ct);
        var classes = await repository.ClassBoardsAsync(ct);
        var students = await repository.ActiveStudentClassIdsAsync(ct);
        var exams = await repository.ExamClassIdsAsync(ct);
        var slots = await repository.TimetableSlotClassIdsAsync(ct);
        var regs = await repository.RegistrationStatusesAsync(ct);
        var boardOf = classes.ToDictionary(c => c.Id, c => c.BoardId);
        int Tally(IEnumerable<int?> classIds, int id) => classIds.Count(c => c is { } cid && boardOf.TryGetValue(cid, out var b) && b == id);
        int Reg(int id, string status) => regs.Count(r => r.BoardId == id && r.Status == status);
        return list.Select(b => new JsonObject
        {
            ["id"] = b.Id,
            ["name"] = b.Name,
            ["classes"] = classes.Count(c => c.BoardId == b.Id),
            ["students"] = Tally(students, b.Id),
            ["exams"] = Tally(exams.Select(c => (int?)c), b.Id),
            ["timetablePeriods"] = Tally(slots.Select(c => (int?)c), b.Id),
            ["registrations"] = new JsonObject
            {
                ["pending"] = Reg(b.Id, "pending"),
                ["submitted"] = Reg(b.Id, "submitted"),
                ["registered"] = Reg(b.Id, "registered"),
            },
        }).ToList();
    }

    public async Task SetEnabledAsync(int id, BoardToggleRequestDto request, CancellationToken ct = default)
    {
        var board = await repository.FindBoardAsync(id, ct) ?? throw HttpException.NotFound("Board not found");
        if (request.IsEnabled == false && await repository.ClassCountAsync(board.Id, ct) > 0)
            throw HttpException.Conflict($"{board.Name} still has classes, so it cannot be switched off");
        board.IsEnabled = request.IsEnabled != false;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static string? TrimOrNull(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public async Task<int> CreateAffiliationAsync(BoardAffiliationRequestDto request, CancellationToken ct = default)
    {
        if (request.BoardId is not { } boardId || !await repository.BoardExistsAsync(boardId, ct)) throw HttpException.BadRequest("Choose a board");
        var status = request.Status ?? "unverified";
        if (!AffiliationStatuses.Contains(status)) throw HttpException.BadRequest("Unknown status");
        if (status == "verified" && (TrimOrNull(request.AffiliationNo) is null || TrimOrNull(request.SourceRef) is null))
            throw HttpException.BadRequest("To mark affiliation verified, give the affiliation number and the document that proves it");
        var row = new BoardAffiliation
        {
            BoardId = boardId,
            BranchId = request.BranchId is { } b && b != 0 ? b : null,
            AffiliationNo = TrimOrNull(request.AffiliationNo),
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            SourceRef = TrimOrNull(request.SourceRef),
            Status = status,
        };
        if (status == "verified")
        {
            row.VerifiedBy = user.Name;
            row.VerifiedOn = Clock.Today();
        }
        repository.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        return row.Id;
    }

    public async Task UpdateAffiliationAsync(int id, BoardAffiliationRequestDto request, CancellationToken ct = default)
    {
        var row = await repository.FindAsync(id, ct) ?? throw HttpException.NotFound("Affiliation record not found");
        var affiliationNo = TrimOrNull(request.AffiliationNo ?? row.AffiliationNo);
        var sourceRef = TrimOrNull(request.SourceRef ?? row.SourceRef);
        var status = request.Status ?? row.Status;
        if (!AffiliationStatuses.Contains(status)) throw HttpException.BadRequest("Unknown status");
        if (status == "verified" && (affiliationNo is null || sourceRef is null))
            throw HttpException.BadRequest("To mark affiliation verified, give the affiliation number and the document that proves it");
        if (status == "verified" && row.Status != "verified")
        {
            row.VerifiedBy = user.Name;
            row.VerifiedOn = Clock.Today();
        }
        row.AffiliationNo = affiliationNo;
        row.SourceRef = sourceRef;
        row.ValidFrom = request.ValidFrom ?? row.ValidFrom;
        row.ValidTo = request.ValidTo ?? row.ValidTo;
        row.Status = status;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<JsonObject> RegistrationsAsync(string? classId, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(classId)) throw HttpException.BadRequest("classId is required");
        var cls = (int.TryParse(classId.Trim(), out var cid) ? await repository.ClassAsync(cid, ct) : null)
            ?? throw HttpException.NotFound("Class not found");
        var board = await boards.OfClassAsync(cls, ct) ?? throw HttpException.NotFound("Board not found");
        var students = await repository.ActiveStudentsOfClassAsync(cls.Id, ct);
        var regs = (await repository.RegistrationsAsync(board.Id, students.Select(s => s.Id).ToList(), ct))
            .GroupBy(r => r.StudentId).ToDictionary(g => g.Key, g => g.Last());
        var rows = new JsonArray();
        foreach (var s in students)
        {
            var r = regs.GetValueOrDefault(s.Id);
            rows.Add(new JsonObject
            {
                ["studentId"] = s.Id,
                ["admissionNo"] = s.AdmissionNo,
                ["name"] = $"{s.FirstName} {s.LastName}",
                ["dob"] = JsonDefaults.Node(s.Dob),
                ["gender"] = s.Gender,
                ["guardianName"] = s.GuardianName,
                ["registrationNo"] = r?.RegistrationNo ?? "",
                ["rollNo"] = r?.RollNo ?? "",
                ["examYear"] = r?.ExamYear,
                ["status"] = r?.Status ?? "pending",
            });
        }
        return new JsonObject
        {
            ["board"] = new JsonObject { ["id"] = board.Id, ["name"] = board.Name },
            ["className"] = $"{cls.Name}-{cls.Section}",
            ["rows"] = rows,
        };
    }

    /// <summary>String(v ?? '').trim().slice(0, 40) || null</summary>
    private static string? Clean(string? v)
    {
        var t = (v ?? "").Trim();
        if (t.Length > 40) t = t[..40];
        return t == "" ? null : t;
    }

    public async Task SaveRegistrationAsync(int studentId, BoardRegistrationRequestDto request, CancellationToken ct = default)
    {
        var student = await repository.StudentWithClassAsync(studentId, ct) ?? throw HttpException.NotFound("Student not found");
        if (student.SchoolClass is null) throw HttpException.BadRequest("The student is not in a class");
        var board = await boards.OfClassAsync(student.SchoolClass, ct) ?? throw HttpException.NotFound("Board not found");
        var status = request.Status ?? "pending";
        if (!RegistrationStatuses.Contains(status)) throw HttpException.BadRequest("Unknown status");
        int? year = null;
        if (!string.IsNullOrEmpty(request.ExamYear))
        {
            var n = Body.AsNumber(request.ExamYear);
            if (n is not { } d || d != Math.Floor(d) || d < 2000 || d > 2100) throw HttpException.BadRequest("Exam year is not valid");
            year = (int)d;
        }
        var registrationNo = Clean(request.RegistrationNo);
        if (status == "registered" && registrationNo is null)
            throw HttpException.BadRequest("A registered student needs the registration number the board issued");
        var row = await repository.FindRegistrationAsync(student.Id, board.Id, ct);
        if (row is null)
        {
            row = new StudentBoardRegistration { StudentId = student.Id, BoardId = board.Id };
            repository.AddRegistration(row);
        }
        row.RegistrationNo = registrationNo;
        row.RollNo = Clean(request.RollNo);
        row.ExamYear = year;
        row.Status = status;
        await unitOfWork.SaveChangesAsync(ct);
    }
}
