using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Portal;

namespace SchoolERP.API.Controllers;

/// <summary>/api/student-accounts (studentAccounts.routes.js): student logins. Admin only (ApiAccessMiddleware).</summary>
[ApiController]
[Route("api/student-accounts")]
public sealed class StudentAccountsController(IStudentAccountService accounts) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await accounts.ListAsync(ct));

    /// <summary>{ studentId, email?, password? } → { id, username, password? } (the password only when the school default was used)</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StudentAccountRequestDto? request, CancellationToken ct) =>
        StatusCode(201, await accounts.CreateAsync(request.OrEmpty(), ct));

    /// <summary>{ password? }: a new password the student must change at the next sign-in.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Reset(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StudentAccountRequestDto? request, CancellationToken ct) =>
        Ok(await accounts.ResetPasswordAsync(id, request.OrEmpty(), ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await accounts.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }
}
