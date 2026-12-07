using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/portal/children/{studentId}/lms (portal.lms.routes.js): the learning platform pages of the parent and student portal. Parents
/// read; only the student records progress, submits work and takes quizzes.
/// </summary>
[ApiController]
[Route("api/portal")]
[PortalAccess]
public sealed class PortalLmsController(IPortalService portal, ILmsLearnerService lms, ICurrentUser user) : ControllerBase
{
    private Task<Student> ChildAsync(int studentId, CancellationToken ct) => portal.ChildAsync(studentId, ct);

    /// <summary>The child, and 403 with <paramref name="message"/> unless the signed-in user is the student.</summary>
    private async Task<Student> OwnStudentAsync(int studentId, string message, CancellationToken ct)
    {
        var student = await ChildAsync(studentId, ct);
        if (user.Role != "student") throw HttpException.Forbidden(message);
        return student;
    }

    [HttpGet("children/{studentId:int}/lms")]
    public async Task<IActionResult> Courses(int studentId, CancellationToken ct) => Ok(await lms.CoursesAsync(await ChildAsync(studentId, ct), ct));

    [HttpGet("children/{studentId:int}/lms/announcements")]
    public async Task<IActionResult> Announcements(int studentId, CancellationToken ct) => Ok(await lms.AnnouncementsAsync(await ChildAsync(studentId, ct), ct));

    [HttpGet("children/{studentId:int}/lms/lessons")]
    public async Task<IActionResult> Lessons(int studentId, CancellationToken ct) => Ok(await lms.LessonsAsync(await ChildAsync(studentId, ct), ct));

    [HttpGet("children/{studentId:int}/lms/lessons/{lessonId:int}/file")]
    public async Task<IResult> LessonFile(int studentId, int lessonId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadLessonFileAsync(await ChildAsync(studentId, ct), lessonId, ct));

    [HttpGet("children/{studentId:int}/lms/parts/{partId:int}/file")]
    public async Task<IResult> PartFile(int studentId, int partId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadPartFileAsync(await ChildAsync(studentId, ct), partId, ct));

    [HttpGet("children/{studentId:int}/lms/materials/{materialId:int}/file")]
    public async Task<IResult> MaterialFile(int studentId, int materialId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadMaterialFileAsync(await ChildAsync(studentId, ct), materialId, ct));

    [HttpGet("children/{studentId:int}/lms/assignments")]
    public async Task<IActionResult> Assignments(int studentId, CancellationToken ct) => Ok(await lms.AssignmentsAsync(await ChildAsync(studentId, ct), ct));

    [HttpGet("children/{studentId:int}/lms/quizzes")]
    public async Task<IActionResult> Quizzes(int studentId, CancellationToken ct) => Ok(await lms.QuizzesAsync(await ChildAsync(studentId, ct), ct));

    [HttpPost("children/{studentId:int}/lms/lessons/{lessonId:int}/complete")]
    public async Task<IActionResult> Complete(int studentId, int lessonId, CancellationToken ct)
    {
        await lms.CompleteLessonAsync(await OwnStudentAsync(studentId, "Only the student can record lesson progress", ct), lessonId, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("children/{studentId:int}/lms/lessons/{lessonId:int}/view")]
    public async Task<IActionResult> View(int studentId, int lessonId, CancellationToken ct) =>
        Ok(await lms.RecordLessonViewAsync(await OwnStudentAsync(studentId, "Only the student can record lesson views", ct), lessonId, ct));

    /// <summary>{ response?, resourceUrl? }</summary>
    [HttpPost("children/{studentId:int}/lms/assignments/{assignmentId:int}/submit")]
    public async Task<IActionResult> Submit(
        int studentId, int assignmentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsSubmitRequestDto? request, CancellationToken ct)
    {
        await lms.SubmitAssignmentAsync(await OwnStudentAsync(studentId, "Only the student can submit their work", ct), assignmentId, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>?name= with the file (PDF, JPEG, PNG or WebP, 5 MB at most) as the raw request body.</summary>
    [HttpPost("children/{studentId:int}/lms/assignments/{assignmentId:int}/file")]
    public async Task<IActionResult> UploadFile(int studentId, int assignmentId, [FromQuery] string? name, CancellationToken ct)
    {
        var student = await OwnStudentAsync(studentId, "Only the student can submit their work", ct);
        var result = await lms.UploadAssignmentFileAsync(student, assignmentId, await Request.ReadBodyAsync(FilesService.MaxBytes, ct), name, ct);
        HttpContext.AuditAs(new { assignmentId, attachmentName = result.AttachmentName, size = result.Size });
        return Ok(result);
    }

    [HttpGet("children/{studentId:int}/lms/assignments/{assignmentId:int}/file")]
    public async Task<IResult> AssignmentFile(int studentId, int assignmentId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadAssignmentFileAsync(await ChildAsync(studentId, ct), assignmentId, ct));

    /// <summary>{ answers: { questionId: answer } }</summary>
    [HttpPost("children/{studentId:int}/lms/quizzes/{quizId:int}/attempts")]
    public async Task<IActionResult> TakeQuiz(
        int studentId, int quizId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsQuizAttemptRequestDto? request, CancellationToken ct) =>
        Ok(await lms.TakeQuizAsync(await OwnStudentAsync(studentId, "Only the student can take this quiz", ct), quizId, request.OrEmpty().Answers, ct));
}
