using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Domain.Entities;
using SchoolERP.Contracts.DTOs.HR;

namespace SchoolERP.Application.Modules.HR;

/// <summary>Job openings and applicants (the Node app's hr/recruitment.service.js). Admin only.</summary>
public sealed partial class RecruitmentService(
    IJobOpeningRepository openings, IJobOpeningQueryRepository openingQueries, IJobApplicantRepository applicants, IStaffRepository staffRepo,
    IUnitOfWork unitOfWork, IStaffService staffService) : IRecruitmentService
{
    /// <summary>Allowed moves. "hired" is only reachable through <see cref="HireAsync"/>, which creates the staff profile.</summary>
    private static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["applied"] = ["shortlisted", "rejected"],
        ["shortlisted"] = ["interviewed", "rejected"],
        ["interviewed"] = ["offered", "rejected"],
        ["offered"] = ["rejected"],
        ["hired"] = [],
        ["rejected"] = ["applied"],
    };

    public async Task<List<object>> ListOpeningsAsync(CancellationToken ct = default)
    {
        var today = Clock.Today();
        var rows = await openingQueries.ListAsync(ct);
        return rows.Select(r => (object)new
        {
            id = r.Id,
            title = r.Title,
            departmentId = r.DepartmentId,
            departmentName = r.DepartmentName,
            vacancies = r.Vacancies,
            description = r.Description,
            closingDate = r.ClosingDate,
            status = r.Status,
            applicants = r.Applicants,
            hired = r.Hired,
            expired = r.Status == "open" && r.ClosingDate is { } d && d < today,
        }).ToList();
    }

    public async Task<int> SaveOpeningAsync(int? id, JobOpeningRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title)) throw HttpException.BadRequest("Job title is required");
        var count = string.IsNullOrEmpty(request.Vacancies) ? 1 : Body.AsNumber(JsonValue.Create(request.Vacancies)) ?? double.NaN;
        if (double.IsNaN(count) || count != Math.Floor(count) || count < 1) throw HttpException.BadRequest("Vacancies must be at least 1");
        var status = string.IsNullOrEmpty(request.Status) ? null : request.Status;
        if (status is not null && status is not ("open" or "closed")) throw HttpException.BadRequest("Status must be open or closed");

        JobOpening opening;
        if (id is null)
        {
            opening = new JobOpening();
            openings.Add(opening);
        }
        else
        {
            opening = await openings.FindAsync(id.Value, ct) ?? throw HttpException.NotFound("Opening not found");
            var hired = await applicants.HiredCountAsync(id.Value, ct);
            if (count < hired) throw HttpException.Conflict($"{hired} people are already hired, so vacancies cannot go below that");
        }
        opening.Title = request.Title.Trim();
        opening.DepartmentId = request.DepartmentId is 0 ? null : request.DepartmentId;
        opening.Vacancies = (int)count;
        opening.Description = string.IsNullOrEmpty(request.Description) ? null : request.Description;
        opening.ClosingDate = request.ClosingDate;
        if (status is not null) opening.Status = status;
        await unitOfWork.SaveChangesAsync(ct);
        return opening.Id;
    }

    public async Task DeleteOpeningAsync(int id, CancellationToken ct = default)
    {
        var opening = await openings.FindAsync(id, ct) ?? throw HttpException.NotFound("Opening not found");
        if (await applicants.AnyForOpeningAsync(id, ct)) throw HttpException.Conflict("This opening has applicants; close it instead of deleting it");
        openings.Remove(opening);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<List<JsonObject>> ListApplicantsAsync(int? openingId, CancellationToken ct = default) =>
        (await applicants.ListWithOpeningAsync(openingId, ct))
        .Select(a =>
        {
            var o = JsonDefaults.ToJsonObject(a);
            o.Remove("JobOpening");
            o["openingTitle"] = a.JobOpening?.Title;
            o["nextStatuses"] = JsonDefaults.Node(Transitions.GetValueOrDefault(a.Status) ?? []);
            return o;
        }).ToList();

    public async Task<int> AddApplicantAsync(JobApplicantRequestDto request, CancellationToken ct = default)
    {
        var openingId = request.OpeningId;
        var opening = openingId is null ? null : await openings.GetAsync(openingId.Value, ct);
        if (opening is null) throw HttpException.NotFound("Opening not found");
        if (opening.Status != "open") throw HttpException.Conflict("This opening is closed");
        if (string.IsNullOrWhiteSpace(request.Name)) throw HttpException.BadRequest("Applicant name is required");
        static string? Opt(string? value) => string.IsNullOrEmpty(value) ? null : value;
        var row = new JobApplicant
        {
            OpeningId = opening.Id, Name = request.Name.Trim(), Email = Opt(request.Email), Phone = Opt(request.Phone),
            Qualification = Opt(request.Qualification), Notes = Opt(request.Notes),
        };
        applicants.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        return row.Id;
    }

    public async Task ChangeStatusAsync(int id, string? status, CancellationToken ct = default)
    {
        var applicant = await applicants.FindAsync(id, ct) ?? throw HttpException.NotFound("Applicant not found");
        if (status is null || !(Transitions.GetValueOrDefault(applicant.Status) ?? []).Contains(status))
            throw HttpException.Conflict($"Cannot move from {applicant.Status} to {status ?? "undefined"}");
        applicant.Status = status;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteApplicantAsync(int id, CancellationToken ct = default)
    {
        var applicant = await applicants.FindAsync(id, ct) ?? throw HttpException.NotFound("Applicant not found");
        if (applicant.Status == "hired") throw HttpException.Conflict("A hired applicant cannot be deleted");
        applicants.Remove(applicant);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Turns an offered applicant into an active staff member, within the opening's vacancies, all in one transaction.</summary>
    public Task<object> HireAsync(int id, ApplicantHireRequestDto request, CancellationToken ct = default) => unitOfWork.InTransactionAsync(async () =>
    {
        var applicant = await applicants.FindAsync(id, ct) ?? throw HttpException.NotFound("Applicant not found");
        if (applicant.Status != "offered") throw HttpException.Conflict("Only applicants who have been offered the job can be hired");
        var opening = await openings.FindAsync(applicant.OpeningId, ct) ?? throw new InvalidOperationException("Sequence contains no elements.");
        var hired = await applicants.HiredCountAsync(opening.Id, ct);
        if (hired >= opening.Vacancies) throw HttpException.Conflict("All vacancies for this opening are filled");

        var parts = Whitespace().Split(applicant.Name.Trim());
        var staff = new Staff
        {
            StaffNo = request.StaffNo?.Trim() is { Length: > 0 } no ? no : await staffService.NextStaffNoAsync(ct),
            FirstName = parts[0],
            LastName = parts.Length > 1 ? string.Join(' ', parts[1..]) : "-",
            Designation = opening.Title,
            DepartmentId = opening.DepartmentId,
            Phone = applicant.Phone,
            Email = applicant.Email,
            JoinDate = request.JoinDate ?? Clock.Today(),
        };
        staffRepo.Add(staff);
        await unitOfWork.SaveChangesAsync(ct);
        applicant.Status = "hired";
        applicant.StaffId = staff.Id;
        if (hired + 1 >= opening.Vacancies) opening.Status = "closed";
        await unitOfWork.SaveChangesAsync(ct);
        return (object)new { staffId = staff.Id, staffNo = staff.StaffNo };
    }, ct);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
