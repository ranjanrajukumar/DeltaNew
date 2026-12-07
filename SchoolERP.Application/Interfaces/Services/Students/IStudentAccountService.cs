using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Portal;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>/api/student-accounts (studentAccounts.routes.js): the office creates, resets and removes student logins.</summary>
public interface IStudentAccountService
{
    Task<List<StudentAccountResponseDto>> ListAsync(CancellationToken ct = default);

    /// <summary>{ id, username, password? }: the password comes back only when the school default was used.</summary>
    Task<JsonObject> CreateAsync(StudentAccountRequestDto request, CancellationToken ct = default);

    /// <summary>Sets a new password the student must change at sign-in: { ok, password? } (the default comes back).</summary>
    Task<JsonObject> ResetPasswordAsync(int id, StudentAccountRequestDto request, CancellationToken ct = default);

    /// <summary>Removes the login; the account link goes with it.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);
}
