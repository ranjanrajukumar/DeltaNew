using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.API.Controllers;

/// <summary>/api/lms assignments, submissions, grading and submitted files (lms.routes.js).</summary>
[ApiController]
[Route("api/lms/courses/{id:int}/assignments")]
public sealed class LmsAssignmentsController(ILmsAssignmentService lms) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int id, CancellationToken ct) => Ok(await lms.ListAssignmentsAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsAssignmentRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SaveAssignmentAsync(id, request.OrEmpty(), null, ct) });

    [HttpPut("{assignmentId:int}")]
    public async Task<IActionResult> Update(
        int id, int assignmentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsAssignmentRequestDto? request, CancellationToken ct)
    {
        await lms.SaveAssignmentAsync(id, request.OrEmpty(), assignmentId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{assignmentId:int}")]
    public async Task<IActionResult> Delete(int id, int assignmentId, CancellationToken ct)
    {
        await lms.DeleteAssignmentAsync(id, assignmentId, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("{assignmentId:int}/submissions")]
    public async Task<IActionResult> Submissions(int id, int assignmentId, CancellationToken ct) => Ok(await lms.ListSubmissionsAsync(id, assignmentId, ct));

    /// <summary>{ score, feedback? }</summary>
    [HttpPut("{assignmentId:int}/submissions/{studentId:int}")]
    public async Task<IActionResult> Grade(
        int id, int assignmentId, int studentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsGradeRequestDto? request, CancellationToken ct)
    {
        await lms.GradeSubmissionAsync(id, assignmentId, studentId, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpGet("{assignmentId:int}/submissions/{studentId:int}/file")]
    public async Task<IResult> SubmissionFile(int id, int assignmentId, int studentId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadSubmissionFileAsync(id, assignmentId, studentId, ct));
}
