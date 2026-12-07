using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Lms;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/lms lessons, lesson parts and course materials with their files (lms.routes.js). Files are sent as the raw request body
/// with ?name= (25 MB at most) and downloaded as private attachments.
/// </summary>
[ApiController]
[Route("api/lms/courses/{id:int}")]
public sealed class LmsContentController(ILmsContentService lms) : ControllerBase
{
    // ---- lessons

    [HttpGet("lessons")]
    public async Task<IActionResult> Lessons(int id, CancellationToken ct) => Ok(await lms.ListLessonsAsync(id, ct));

    [HttpPost("lessons")]
    public async Task<IActionResult> CreateLesson(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsLessonRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SaveLessonAsync(id, request.OrEmpty(), null, ct) });

    [HttpPut("lessons/{lessonId:int}")]
    public async Task<IActionResult> UpdateLesson(
        int id, int lessonId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsLessonRequestDto? request, CancellationToken ct)
    {
        await lms.SaveLessonAsync(id, request.OrEmpty(), lessonId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("lessons/{lessonId:int}")]
    public async Task<IActionResult> DeleteLesson(int id, int lessonId, CancellationToken ct)
    {
        await lms.DeleteLessonAsync(id, lessonId, ct);
        return Ok(new { ok = true });
    }

    /// <summary>?name= with the file as the raw request body.</summary>
    [HttpPost("lessons/{lessonId:int}/file")]
    public async Task<IActionResult> UploadLessonFile(int id, int lessonId, [FromQuery] string? name, CancellationToken ct)
    {
        var result = await lms.UploadLessonFileAsync(id, lessonId, await Request.ReadBodyAsync(LmsRules.MaxLessonUpload, ct), name, ct);
        HttpContext.AuditAs(new { courseId = id, lessonId, attachmentName = result.AttachmentName, size = result.Size });
        return Ok(result);
    }

    [HttpGet("lessons/{lessonId:int}/file")]
    public async Task<IResult> LessonFile(int id, int lessonId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadLessonFileAsync(id, lessonId, ct));

    // ---- lesson parts

    [HttpGet("lessons/{lessonId:int}/parts")]
    public async Task<IActionResult> Parts(int id, int lessonId, CancellationToken ct) => Ok(await lms.ListPartsAsync(id, lessonId, ct));

    [HttpPost("lessons/{lessonId:int}/parts")]
    public async Task<IActionResult> CreatePart(
        int id, int lessonId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsPartRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SavePartAsync(id, lessonId, request.OrEmpty(), null, ct) });

    [HttpPut("lessons/{lessonId:int}/parts/{partId:int}")]
    public async Task<IActionResult> UpdatePart(
        int id, int lessonId, int partId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsPartRequestDto? request, CancellationToken ct)
    {
        await lms.SavePartAsync(id, lessonId, request.OrEmpty(), partId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("lessons/{lessonId:int}/parts/{partId:int}")]
    public async Task<IActionResult> DeletePart(int id, int lessonId, int partId, CancellationToken ct)
    {
        await lms.DeletePartAsync(id, lessonId, partId, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("lessons/{lessonId:int}/parts/{partId:int}/file")]
    public async Task<IActionResult> UploadPartFile(int id, int lessonId, int partId, [FromQuery] string? name, CancellationToken ct)
    {
        var result = await lms.UploadPartFileAsync(id, lessonId, partId, await Request.ReadBodyAsync(LmsRules.MaxLessonUpload, ct), name, ct);
        HttpContext.AuditAs(new { courseId = id, lessonId, partId, attachmentName = result.AttachmentName, size = result.Size });
        return Ok(result);
    }

    [HttpGet("lessons/{lessonId:int}/parts/{partId:int}/file")]
    public async Task<IResult> PartFile(int id, int lessonId, int partId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadPartFileAsync(id, lessonId, partId, ct));

    // ---- materials

    [HttpGet("materials")]
    public async Task<IActionResult> Materials(int id, CancellationToken ct) => Ok(await lms.ListMaterialsAsync(id, ct));

    [HttpPost("materials")]
    public async Task<IActionResult> CreateMaterial(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsMaterialRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SaveMaterialAsync(id, request.OrEmpty(), null, ct) });

    [HttpPut("materials/{materialId:int}")]
    public async Task<IActionResult> UpdateMaterial(
        int id, int materialId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsMaterialRequestDto? request, CancellationToken ct)
    {
        await lms.SaveMaterialAsync(id, request.OrEmpty(), materialId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("materials/{materialId:int}")]
    public async Task<IActionResult> DeleteMaterial(int id, int materialId, CancellationToken ct)
    {
        await lms.DeleteMaterialAsync(id, materialId, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("materials/{materialId:int}/file")]
    public async Task<IActionResult> UploadMaterialFile(int id, int materialId, [FromQuery] string? name, CancellationToken ct)
    {
        var result = await lms.UploadMaterialFileAsync(id, materialId, await Request.ReadBodyAsync(LmsRules.MaxLessonUpload, ct), name, ct);
        HttpContext.AuditAs(new { courseId = id, materialId, attachmentName = result.AttachmentName, size = result.Size });
        return Ok(result);
    }

    [HttpGet("materials/{materialId:int}/file")]
    public async Task<IResult> MaterialFile(int id, int materialId, CancellationToken ct) =>
        RawUpload.Attachment(Response, await lms.ReadMaterialFileAsync(id, materialId, ct));
}
