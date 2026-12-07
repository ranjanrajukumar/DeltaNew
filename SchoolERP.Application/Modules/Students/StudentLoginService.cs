using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Students;

/// <inheritdoc cref="IStudentLoginService"/>
public sealed partial class StudentLoginService(
    IUserRepository users, IStudentAccountRepository accounts, ISettingsReader settings, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : IStudentLoginService
{
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no look-alikes (0/O, 1/l/I)

    private static string StartingPassword(int length = 8) =>
        new(Enumerable.Range(0, length).Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());

    public async Task<string> DefaultPasswordAsync(CancellationToken ct = default) =>
        (await settings.GetStringAsync("student.defaultPassword", ct)).Trim();

    public async Task<string> LoginEmailForAsync(string admissionNo, CancellationToken ct = default)
    {
        var b = NonAlnum().Replace(admissionNo.ToLowerInvariant(), ".").Trim('.');
        if (b == "") b = "student";
        for (var n = 0; ; n++)
        {
            var email = $"{b}{(n > 0 ? $".{n}" : "")}@student.school";
            if (!await users.EmailTakenAsync(email, ct)) return email;
        }
    }

    public async Task<JsonObject?> CreateLoginAsync(Student student, CancellationToken ct = default)
    {
        if (await accounts.StudentHasLoginAsync(student.Id, ct)) return null;
        var configured = await DefaultPasswordAsync(ct);
        var password = configured != "" ? configured : StartingPassword();
        var user = new User
        {
            Name = $"{student.FirstName} {student.LastName}",
            Email = await LoginEmailForAsync(student.AdmissionNo, ct),
            Role = "student",
            PasswordHash = hasher.Hash(password),
            MustChangePassword = true,
        };
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        accounts.Add(new StudentAccount { UserId = user.Id, StudentId = student.Id });
        await unitOfWork.SaveChangesAsync(ct);
        return new JsonObject { ["username"] = student.AdmissionNo, ["password"] = password, ["isDefault"] = configured != "" };
    }

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonAlnum();
}
