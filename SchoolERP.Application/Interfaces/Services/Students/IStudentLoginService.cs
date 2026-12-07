using System.Text.Json.Nodes;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Student logins (studentLogin.service.js): the admission number is the username, the users row gets a generated email, and the
/// starting password (the school default or a random one) must be changed at the first sign-in.
/// </summary>
public interface IStudentLoginService
{
    /// <summary>The school's default student password (Settings → Student login), or "" when each student gets a random one.</summary>
    Task<string> DefaultPasswordAsync(CancellationToken ct = default);

    /// <summary>The generated login email for an admission number, made unique if it is already taken.</summary>
    Task<string> LoginEmailForAsync(string admissionNo, CancellationToken ct = default);

    /// <summary>Creates the student's login unless they have one: { username, password, isDefault } for the office, else null.</summary>
    Task<JsonObject?> CreateLoginAsync(Student student, CancellationToken ct = default);
}
