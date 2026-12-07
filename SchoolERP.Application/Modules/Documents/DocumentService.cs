using System.Security.Cryptography;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Documents;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Documents;

/// <inheritdoc cref="IDocumentService"/>
public sealed class DocumentService(
    IDocumentRepository documents, IStudentRepository students, IUserRepository users, IDocumentTemplateService templates,
    IStudentLeaveService leaves, ISettingsReader settings, IPushService push, ICurrentUser user, IUnitOfWork unitOfWork) : IDocumentService
{
    private static readonly Dictionary<string, string> Prefix = new() { ["bonafide"] = "BON", ["transfer"] = "TC", ["character"] = "CHR", ["fee"] = "FEE" };

    private static readonly Dictionary<string, string> TypeLabel = new()
    {
        ["bonafide"] = "Bonafide certificate", ["transfer"] = "Transfer certificate", ["character"] = "Character certificate", ["fee"] = "Fee certificate",
    };

    private static string? ClassName(SchoolClass? c) => c is null ? null : $"{c.Name}-{c.Section}";

    private static DocumentResponseDto Shape(DocumentRequest r) => new(
        r.Id, r.StudentId, r.Type, TypeLabel.GetValueOrDefault(r.Type), r.Purpose, r.Status, r.CertificateNo, r.IssuedOn, r.Remarks, r.CreatedAt,
        r.RequestedByRole, r.DecidedByName, r.DecidedOn,
        r.Student is null ? null : $"{r.Student.FirstName} {r.Student.LastName}", r.Student?.AdmissionNo);

    public async Task<List<DocumentResponseDto>> ListAsync(string? status, string? type, int? studentId, CancellationToken ct = default) =>
        (await documents.ListAsync(string.IsNullOrEmpty(status) ? null : status, string.IsNullOrEmpty(type) ? null : type, studentId is 0 ? null : studentId, ct))
        .Select(Shape).ToList();

    public async Task<int> CreateAsync(DocumentRequestDto request, string requestedByRole, CancellationToken ct = default)
    {
        DocumentTemplateService.CheckType(request.Type);
        var student = request.StudentId is { } sid ? await students.GetAsync(sid, ct) : null;
        if (student is null) throw HttpException.NotFound("Student not found");
        // One open request per student and certificate type is enough; a duplicate is almost always a double click.
        if (await documents.OpenRequestExistsAsync(student.Id, request.Type!, ct)) throw HttpException.Conflict("There is already an open request for this certificate");
        var row = new DocumentRequest
        {
            StudentId = student.Id, Type = request.Type!, Purpose = string.IsNullOrEmpty(request.Purpose) ? null : request.Purpose,
            Status = "requested", RequestedBy = user.Id, RequestedByRole = requestedByRole,
        };
        documents.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        // the office is told a request is waiting
        var purpose = string.IsNullOrEmpty(request.Purpose) ? "" : $" ({request.Purpose})";
        await push.NotifyUsersAsync(
            (await users.IdsWithRolesAsync(["admin"], ct)).Select(i => (int?)i),
            "Certificate requested", $"{student.FirstName} {student.LastName}: {TypeLabel[row.Type]}{purpose}", "/documents", ct);
        return row.Id;
    }

    private async Task<(decimal Billed, decimal Paid, long OutstandingCents)> FeePositionAsync(int studentId, CancellationToken ct)
    {
        var fees = await documents.FeesAsync(studentId, ct);
        long billed = fees.Sum(f => (long)Math.Round(f.Amount * 100)), paid = fees.Sum(f => (long)Math.Round(f.Paid * 100));
        return (billed / 100m, paid / 100m, billed - paid);
    }

    /// <summary>The facts printed on a certificate, frozen at issue time so a reprint never changes.</summary>
    private async Task<JsonObject> SnapshotAsync(DocumentRequest request, Student student, DocumentIssueRequestDto input, CancellationToken ct)
    {
        var facts = new JsonObject
        {
            ["studentName"] = $"{student.FirstName} {student.LastName}",
            ["admissionNo"] = student.AdmissionNo,
            ["dob"] = JsonDefaults.Node(student.Dob),
            ["gender"] = student.Gender,
            ["guardianName"] = student.GuardianName,
            ["className"] = ClassName(student.SchoolClass),
            ["academicYear"] = await documents.CurrentYearAsync(ct),
            ["purpose"] = request.Purpose,
        };
        static string Conduct(string? v) => v?.Trim() is { Length: > 0 } t ? t : "Good";

        switch (request.Type)
        {
            case "character":
                facts["conduct"] = Conduct(input.Conduct);
                break;
            case "fee":
            {
                var (billed, paid, outstanding) = await FeePositionAsync(student.Id, ct);
                facts["feesBilled"] = billed;
                facts["feesPaid"] = paid;
                facts["feesOutstanding"] = outstanding / 100m;
                break;
            }
            case "transfer":
            {
                var (_, _, outstanding) = await FeePositionAsync(student.Id, ct);
                if (outstanding > 0 && input.Override != true)
                    throw HttpException.Conflict($"The student still owes {outstanding / 100m}. Clear the dues, or issue with the override option.");
                facts["conduct"] = Conduct(input.Conduct);
                facts["leavingDate"] = string.IsNullOrEmpty(input.LeavingDate) ? Clock.TodayText() : input.LeavingDate;
                facts["leavingReason"] = input.LeavingReason?.Trim() is { Length: > 0 } reason ? reason : request.Purpose ?? "Parent’s request";
                facts["duesCleared"] = outstanding <= 0;
                break;
            }
        }
        if (await templates.CustomBodyAsync(request.Type, ct) is { } body) facts["templateBody"] = body;
        return facts;
    }

    public async Task<CertificateIssuedDto> IssueAsync(int id, DocumentIssueRequestDto request, CancellationToken ct = default)
    {
        var issued = await unitOfWork.InTransactionAsync(async () =>
        {
            var row = await documents.LockAsync(id, ct) ?? throw HttpException.NotFound("Request not found");
            if (row.Status != "requested") throw HttpException.Conflict($"This request is already {row.Status}");
            var student = await documents.StudentWithClassAsync(row.StudentId, ct) ?? throw HttpException.NotFound("Student not found");
            var snapshot = await SnapshotAsync(row, student, request, ct);

            row.Status = "issued";
            row.IssuedOn = Clock.Today();
            row.Remarks = string.IsNullOrEmpty(request.Remarks) ? null : request.Remarks;
            row.Snapshot = snapshot.ToJsonString(JsonDefaults.Options);
            row.DecidedBy = user.Id;
            row.DecidedByName = user.Name;
            row.DecidedOn = DateTime.UtcNow;
            row.CertificateNo = "TMP-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(10)).ToLowerInvariant();
            await unitOfWork.SaveChangesAsync(ct);
            row.CertificateNo = Numbering.Format(await settings.GetStringAsync("numbering.certificate", ct), row.Id, type: Prefix[row.Type]);
            if (row.Type == "transfer") student.Status = "inactive";
            await unitOfWork.SaveChangesAsync(ct);
            return row;
        }, ct);
        await TellFamilyAsync(issued, "Certificate issued",
            $"{TypeLabel[issued.Type]} (no. {issued.CertificateNo}) is ready. You can view and print it from Certificates & Documents.", ct);
        return new CertificateIssuedDto(issued.CertificateNo!);
    }

    /// <summary>Tells the student, the parents and whoever asked what became of a request.</summary>
    private async Task TellFamilyAsync(DocumentRequest request, string title, string body, CancellationToken ct)
    {
        var student = await students.GetAsync(request.StudentId, ct);
        var ids = await leaves.FamilyUserIdsAsync(request.StudentId, ct);
        ids.Add(request.RequestedBy);
        await push.NotifyUsersAsync(ids, title, $"{student?.FirstName} {student?.LastName}: {body}", "/portal?tab=Documents", ct);
    }

    public async Task RejectAsync(int id, string? remarks, CancellationToken ct = default)
    {
        var row = await documents.FindAsync(id, ct) ?? throw HttpException.NotFound("Request not found");
        if (row.Status != "requested") throw HttpException.Conflict($"This request is already {row.Status}");
        var reason = (remarks ?? "").Trim();
        if (reason == "") throw HttpException.BadRequest("Give a reason for rejecting");
        row.Status = "rejected";
        row.Remarks = reason;
        row.DecidedBy = user.Id;
        row.DecidedByName = user.Name;
        row.DecidedOn = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
        await TellFamilyAsync(row, "Certificate request not approved", $"{TypeLabel[row.Type]} was not approved: {reason}", ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var row = await documents.FindAsync(id, ct) ?? throw HttpException.NotFound("Request not found");
        if (row.Status == "issued") throw HttpException.Conflict("An issued certificate is part of the register and cannot be deleted");
        documents.Remove(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<SchoolInfoDto> SchoolAsync(CancellationToken ct)
    {
        var p = await settings.SchoolProfileAsync(ct);
        return new SchoolInfoDto(p.Name, p.Address, p.Phone, p.Email, p.Principal);
    }

    public async Task<PrintableCertificateDto> PrintableAsync(int id, int? studentId = null, CancellationToken ct = default)
    {
        var row = await documents.GetAsync(id, ct);
        if (row is null || (studentId is not null && row.StudentId != studentId)) throw HttpException.NotFound("Certificate not found");
        if (row.Status != "issued") throw HttpException.Conflict("This certificate has not been issued yet");
        var school = await SchoolAsync(ct);
        return new PrintableCertificateDto(
            school.Name, school, row.Type, TypeLabel.GetValueOrDefault(row.Type), row.CertificateNo, row.IssuedOn, row.Remarks,
            row.Snapshot is null ? null : JsonNode.Parse(row.Snapshot));
    }

    public async Task<IdCardsDto<StudentIdCardDto>> IdCardsAsync(int? classId, int? studentId, CancellationToken ct = default)
    {
        var rows = await documents.CardStudentsAsync(classId is 0 ? null : classId, studentId is 0 ? null : studentId, ct);
        var year = await documents.CurrentYearAsync(ct);
        var withPhoto = await documents.WithPhotoAsync("student", rows.Select(s => s.Id).ToList(), ct);
        var school = await SchoolAsync(ct);
        return new IdCardsDto<StudentIdCardDto>(school.Name, year, rows.Select(s => new StudentIdCardDto(
            s.Id, $"{s.FirstName} {s.LastName}", s.AdmissionNo, s.RollNo, ClassName(s.SchoolClass), s.Dob, s.GuardianName, s.GuardianPhone,
            withPhoto.Contains(s.Id))).ToList());
    }

    public async Task<IdCardsDto<StaffIdCardDto>> StaffIdCardsAsync(int? staffId, int? departmentId, CancellationToken ct = default)
    {
        var rows = await documents.CardStaffAsync(staffId is 0 ? null : staffId, departmentId is 0 ? null : departmentId, ct);
        var withPhoto = await documents.WithPhotoAsync("staff", rows.Select(s => s.Id).ToList(), ct);
        var school = await SchoolAsync(ct);
        return new IdCardsDto<StaffIdCardDto>(school.Name, await documents.CurrentYearAsync(ct), rows.Select(s => new StaffIdCardDto(
            s.Id, $"{s.FirstName} {s.LastName}", s.StaffNo, s.Designation, s.Department?.Name, s.Phone, s.Email, s.JoinDate,
            withPhoto.Contains(s.Id))).ToList());
    }
}
