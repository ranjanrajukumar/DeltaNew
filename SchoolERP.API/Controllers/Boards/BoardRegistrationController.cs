using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Boards;

namespace SchoolERP.API.Controllers;

/// <summary>/api/board-registration: students' registration numbers with their class's board (boardRegistration.routes.js; admin).</summary>
[ApiController]
[Route("api/board-registration")]
[RequireRole("admin")]
public sealed class BoardRegistrationController(IBoardAdminService admin) : ControllerBase
{
    /// <summary>?classId= : the class's board and each active student with their registration for it.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? classId, CancellationToken ct) => Ok(await admin.RegistrationsAsync(classId, ct));

    /// <summary>{ registrationNo, rollNo, examYear, status }: the board comes from the student's class, never from the request.</summary>
    [HttpPut("{studentId:int}")]
    public async Task<IActionResult> Save(int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] BoardRegistrationRequestDto? request, CancellationToken ct)
    {
        await admin.SaveRegistrationAsync(studentId, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }
}
