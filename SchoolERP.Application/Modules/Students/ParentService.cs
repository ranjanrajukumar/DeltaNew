using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Portal;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Students;

/// <inheritdoc cref="IParentService"/>
public sealed partial class ParentService(
    IParentRepository parents, IStudentRepository students, IUserRepository users, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : IParentService
{
    private const int MinPassword = 8;

    /// <summary>The profile details beyond the login (parentFields.js): label, max length, and how to read/write each.</summary>
    private sealed record Detail(string Label, int Max, Func<ParentRequestDto, string?> From, Action<Parent, string?> To);

    private static readonly Detail[] Details =
    [
        new("Alternate phone", 20, r => r.AlternatePhone, (p, v) => p.AlternatePhone = v),
        new("Occupation", 100, r => r.Occupation, (p, v) => p.Occupation = v),
        new("Employer / business", 120, r => r.Employer, (p, v) => p.Employer = v),
        new("Aadhaar / national ID no", 20, r => r.NationalId, (p, v) => p.NationalId = v),
        new("Address", 255, r => r.Address, (p, v) => p.Address = v),
        new("City / town", 80, r => r.City, (p, v) => p.City = v),
        new("State", 80, r => r.State, (p, v) => p.State = v),
        new("PIN / postal code", 12, r => r.Pincode, (p, v) => p.Pincode = v),
    ];

    private static ParentResponseDto Shape(Parent p) => new(
        p.Id, p.Name, p.Phone, p.AlternatePhone, p.Occupation, p.Employer, p.NationalId, p.Address, p.City, p.State, p.Pincode, p.User!.Email,
        p.ParentStudents.Where(l => l.Student is not null).OrderBy(l => l.Id).Select(l => new ParentChildDto(
            l.Student!.Id, l.Relation, $"{l.Student.FirstName} {l.Student.LastName}", l.Student.AdmissionNo,
            l.Student.SchoolClass is { } c ? $"{c.Name}-{c.Section}" : null)).ToList());

    /// <summary>The first problem with the detail fields (parentProblems), or null when they are fine.</summary>
    private static string? Problem(ParentRequestDto r)
    {
        foreach (var d in Details)
            if (d.From(r) is { Length: > 0 } v && v.Length > d.Max) return $"{d.Label} must be {d.Max} characters or fewer";
        if (!string.IsNullOrEmpty(r.Phone) && !Phone().IsMatch(r.Phone)) return "Phone is invalid";
        if (!string.IsNullOrEmpty(r.AlternatePhone) && !Phone().IsMatch(r.AlternatePhone)) return "Alternate phone is invalid";
        if (!string.IsNullOrEmpty(r.Pincode) && !Pincode().IsMatch(r.Pincode)) return "PIN / postal code is invalid";
        if (!string.IsNullOrEmpty(r.NationalId) && !NationalId().IsMatch(r.NationalId))
            return "Aadhaar / national ID must be 4 to 20 letters, digits or dashes";
        return null;
    }

    /// <summary>Copies the detail fields that were sent: trimmed, '' becomes null (pickDetails).</summary>
    private static void ApplyDetails(Parent p, ParentRequestDto r)
    {
        foreach (var d in Details)
            if (d.From(r) is { } v)
                d.To(p, v.Trim() is { Length: > 0 } t ? t : null);
    }

    private static void CheckPassword(string? password)
    {
        if ((password ?? "").Length < MinPassword) throw HttpException.BadRequest($"Password must be at least {MinPassword} characters");
    }

    public async Task<List<ParentResponseDto>> ListAsync(CancellationToken ct = default) =>
        (await parents.ListWithChildrenAsync(ct)).Select(Shape).ToList();

    public async Task<int> CreateAsync(ParentRequestDto request, CancellationToken ct = default)
    {
        var name = (request.Name ?? "").Trim();
        if (name == "") throw HttpException.BadRequest("Name is required");
        CheckPassword(request.Password);
        if (Problem(request) is { } problem) throw HttpException.BadRequest(problem);

        var parent = await unitOfWork.InTransactionAsync(async () =>
        {
            var user = new User { Name = name, Email = request.Email!, Role = "parent", PasswordHash = hasher.Hash(request.Password!) };
            users.Add(user);
            await unitOfWork.SaveChangesAsync(ct);
            var p = new Parent { UserId = user.Id, Name = name, Phone = string.IsNullOrEmpty(request.Phone) ? null : request.Phone };
            ApplyDetails(p, request);
            parents.Add(p);
            await unitOfWork.SaveChangesAsync(ct);
            return p;
        }, ct);
        return parent.Id;
    }

    public async Task UpdateAsync(int id, ParentRequestDto request, CancellationToken ct = default)
    {
        var parent = await parents.FindAsync(id, ct) ?? throw HttpException.NotFound("Parent not found");
        if (!string.IsNullOrEmpty(request.Password)) CheckPassword(request.Password);
        if (Problem(request) is { } problem) throw HttpException.BadRequest(problem);

        await unitOfWork.InTransactionAsync(async () =>
        {
            var name = string.IsNullOrEmpty(request.Name) ? null : request.Name.Trim();
            if (name is not null) parent.Name = name;
            if (request.Phone is not null) parent.Phone = request.Phone == "" ? null : request.Phone;
            ApplyDetails(parent, request);
            if (await users.FindAsync(parent.UserId, ct) is { } user)
            {
                if (name is not null) user.Name = name;
                if (!string.IsNullOrEmpty(request.Password)) user.PasswordHash = hasher.Hash(request.Password);
            }
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var parent = await parents.GetAsync(id, ct) ?? throw HttpException.NotFound("Parent not found");
        if (await users.FindAsync(parent.UserId, ct) is { } user)
        {
            users.Remove(user);
            await unitOfWork.SaveChangesAsync(ct);
        }
    }

    public async Task LinkStudentAsync(int id, ParentLinkRequestDto request, CancellationToken ct = default)
    {
        if (!await parents.ExistsAsync(id, ct)) throw HttpException.NotFound("Parent not found");
        if (request.StudentId is not { } studentId || studentId == 0 || !await students.ExistsAsync(studentId, ct))
            throw HttpException.NotFound("Student not found");
        if (await parents.FindLinkAsync(id, studentId, ct) is not null) throw HttpException.Conflict("This student is already linked to the parent");
        parents.AddLink(new ParentStudent
        {
            ParentId = id, StudentId = studentId, Relation = (request.Relation ?? "").Trim() is { Length: > 0 } r ? r : "Guardian",
        });
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task UnlinkStudentAsync(int id, int studentId, CancellationToken ct = default)
    {
        var link = await parents.FindLinkAsync(id, studentId, ct) ?? throw HttpException.NotFound("Link not found");
        parents.RemoveLink(link);
        await unitOfWork.SaveChangesAsync(ct);
    }

    [GeneratedRegex(@"^[0-9+\-\s()]{7,20}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 -]{2,11}$")]
    private static partial Regex Pincode();

    [GeneratedRegex(@"^[A-Za-z0-9-]{4,20}$")]
    private static partial Regex NationalId();
}
