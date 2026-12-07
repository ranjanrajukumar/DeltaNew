using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Portal;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Students;

/// <inheritdoc cref="IStudentAccountService"/>
public sealed class StudentAccountService(
    IStudentAccountRepository accounts, IStudentRepository students, IUserRepository users, IStudentLoginService logins,
    IPasswordHasher hasher, IUnitOfWork unitOfWork) : IStudentAccountService
{
    private const int MinPassword = 8;

    private static string? ClassName(SchoolClass? c) => c is null ? null : $"{c.Name}-{c.Section}";

    /// <summary>A typed password, or (left blank) the school's default student password.</summary>
    private async Task<string> PasswordOrDefaultAsync(string typed, CancellationToken ct)
    {
        var password = typed != "" ? typed : await logins.DefaultPasswordAsync(ct);
        if (password == "") throw HttpException.BadRequest("Enter a password, or set a default student password under Settings → Student login");
        if (password.Length < MinPassword) throw HttpException.BadRequest($"Password must be at least {MinPassword} characters");
        return password;
    }

    public async Task<List<StudentAccountResponseDto>> ListAsync(CancellationToken ct = default) =>
        (await accounts.ListWithStudentAsync(ct)).Select(a => new StudentAccountResponseDto(
            a.Id, a.StudentId, a.User!.Email, $"{a.Student!.FirstName} {a.Student.LastName}", a.Student.AdmissionNo,
            ClassName(a.Student.SchoolClass), a.Student.Status)).ToList();

    public async Task<JsonObject> CreateAsync(StudentAccountRequestDto request, CancellationToken ct = default)
    {
        var typed = (request.Password ?? "").Trim();
        var password = await PasswordOrDefaultAsync(typed, ct);
        var student = request.StudentId is { } sid and not 0 ? await students.GetAsync(sid, ct) : null;
        if (student is null) throw HttpException.NotFound("Student not found");
        if (student.Status != "active") throw HttpException.Conflict("Only active students can have a login");
        if (await accounts.StudentHasLoginAsync(student.Id, ct)) throw HttpException.Conflict("This student already has a login");

        var account = await unitOfWork.InTransactionAsync(async () =>
        {
            var email = (request.Email ?? "").Trim();
            var user = new User
            {
                Name = $"{student.FirstName} {student.LastName}",
                Email = email != "" ? email : await logins.LoginEmailForAsync(student.AdmissionNo, ct),
                Role = "student",
                PasswordHash = hasher.Hash(password),
                MustChangePassword = true,
            };
            users.Add(user);
            await unitOfWork.SaveChangesAsync(ct);
            var row = new StudentAccount { UserId = user.Id, StudentId = student.Id };
            accounts.Add(row);
            await unitOfWork.SaveChangesAsync(ct);
            return row;
        }, ct);

        var result = new JsonObject { ["id"] = account.Id, ["username"] = student.AdmissionNo };
        if (typed == "") result["password"] = password;
        return result;
    }

    public async Task<JsonObject> ResetPasswordAsync(int id, StudentAccountRequestDto request, CancellationToken ct = default)
    {
        var account = await accounts.GetAsync(id, ct) ?? throw HttpException.NotFound("Account not found");
        var typed = (request.Password ?? "").Trim();
        var password = await PasswordOrDefaultAsync(typed, ct);
        var user = await users.FindAsync(account.UserId, ct);
        if (user is not null)
        {
            user.PasswordHash = hasher.Hash(password);
            user.MustChangePassword = true;
            await unitOfWork.SaveChangesAsync(ct);
        }
        var result = new JsonObject { ["ok"] = true };
        if (typed == "") result["password"] = password;
        return result;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var account = await accounts.GetAsync(id, ct) ?? throw HttpException.NotFound("Account not found");
        if (await users.FindAsync(account.UserId, ct) is { } user)
        {
            users.Remove(user);
            await unitOfWork.SaveChangesAsync(ct);
        }
    }
}
