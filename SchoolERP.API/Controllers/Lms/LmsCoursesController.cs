using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/lms courses, enrollments, modules, announcements and the gradebook (lms.routes.js). Every staff role reads, admins and teachers
/// write (ApiAccessMiddleware); a teacher manages only courses of their classes and subjects.
/// </summary>
[ApiController]
[Route("api/lms")]
public sealed class LmsCoursesController(ILmsCourseService lms) : ControllerBase
{
    [HttpGet("courses")]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await lms.ListCoursesAsync(ct));

    /// <summary>{ classId, subjectId, title, description?, tags?, bannerImage?, certificateEnabled? }</summary>
    [HttpPost("courses")]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsCourseRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.CreateCourseAsync(request.OrEmpty(), ct) });

    [HttpPut("courses/{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsCourseRequestDto? request, CancellationToken ct)
    {
        await lms.UpdateCourseAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("courses/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await lms.DeleteCourseAsync(id, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("courses/{id:int}/enrollments")]
    public async Task<IActionResult> Enrollments(int id, CancellationToken ct) => Ok(await lms.EnrollmentsAsync(id, ct));

    /// <summary>{ studentIds: [] }</summary>
    [HttpPut("courses/{id:int}/enrollments")]
    public async Task<IActionResult> SaveEnrollments(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsEnrollmentsRequestDto? request, CancellationToken ct) =>
        Ok(await lms.SaveEnrollmentsAsync(id, request.OrEmpty().StudentIds, ct));

    [HttpGet("courses/{id:int}/modules")]
    public async Task<IActionResult> Modules(int id, CancellationToken ct) => Ok(await lms.ListModulesAsync(id, ct));

    [HttpPost("courses/{id:int}/modules")]
    public async Task<IActionResult> CreateModule(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsModuleRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SaveModuleAsync(id, request.OrEmpty(), null, ct) });

    [HttpPut("courses/{id:int}/modules/{moduleId:int}")]
    public async Task<IActionResult> UpdateModule(
        int id, int moduleId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsModuleRequestDto? request, CancellationToken ct)
    {
        await lms.SaveModuleAsync(id, request.OrEmpty(), moduleId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("courses/{id:int}/modules/{moduleId:int}")]
    public async Task<IActionResult> DeleteModule(int id, int moduleId, CancellationToken ct)
    {
        await lms.DeleteModuleAsync(id, moduleId, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("courses/{id:int}/announcements")]
    public async Task<IActionResult> Announcements(int id, CancellationToken ct) => Ok(await lms.ListAnnouncementsAsync(id, ct));

    [HttpPost("courses/{id:int}/announcements")]
    public async Task<IActionResult> CreateAnnouncement(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsAnnouncementRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.CreateAnnouncementAsync(id, request.OrEmpty(), ct) });

    [HttpDelete("courses/{id:int}/announcements/{announcementId:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id, int announcementId, CancellationToken ct)
    {
        await lms.DeleteAnnouncementAsync(id, announcementId, ct);
        return Ok(new { ok = true });
    }

    /// <summary>The gradebook (also served as /gradebook).</summary>
    [HttpGet("courses/{id:int}/progress")]
    public async Task<IActionResult> Progress(int id, CancellationToken ct) => Ok(await lms.GradebookAsync(id, ct));

    [HttpGet("courses/{id:int}/gradebook")]
    public async Task<IActionResult> Gradebook(int id, CancellationToken ct) => Ok(await lms.GradebookAsync(id, ct));
}
