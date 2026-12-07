using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Application.Modules.HR;
using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Contracts.DTOs.HR;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

// Staff and HR: staff records, departments, designations, staff attendance and leave, payroll, recruitment, reviews and files.

/// <summary>/api/staff: any staff role reads (what they see depends on their role), only an admin changes (hr/staff.routes.js).</summary>
[ApiController]
[Route("api/staff")]
public sealed class StaffController(IStaffService staff, ICurrentUser user) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await staff.ListAsync(user.Role, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(await staff.GetAsync(id, user.Role, ct));

    /// <summary>{ firstName, lastName, staffNo? (blank = next number), designation, departmentId, phone, email, joinDate, status, ...every detail in StaffService.Details }</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StaffRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await staff.CreateAsync(request.OrEmpty(), ct) });

    /// <summary>Any of the create fields; only those sent change (the staff number is never blanked).</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StaffRequestDto? request, CancellationToken ct)
    {
        await staff.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>Refused while the person has payslips; mark them inactive instead.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await staff.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }
}
