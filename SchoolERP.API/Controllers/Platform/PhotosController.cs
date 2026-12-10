using Microsoft.AspNetCore.Mvc;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;

namespace SchoolERP.API.Controllers;

/// <summary>/api/photos/{entity}/{id}: the picture of a student, staff member, enquiry (and their signatures) or the school logo.</summary>
[ApiController]
[Route("api/photos")]
public sealed class PhotosController(IPhotosService photos) : ControllerBase
{
    /// <summary>GET /api/photos/has/student?ids=1,2,3 -> [1, 3]: which of these records have a photo.</summary>
    [HttpGet("has/{entity}")]
    public async Task<IActionResult> Has(string entity, [FromQuery] string? ids, CancellationToken ct) =>
        Ok(await photos.WhichHavePhotoAsync(entity, ids, ct));

    [HttpGet("{entity}/{id}")]
    public async Task<IResult> Get(string entity, string id, CancellationToken ct) =>
        await photos.ReadAsync(entity, id, ct) is { } photo
            ? RawUpload.File(Response, photo, "private, no-cache")
            : Results.NotFound(new { error = "No photo" }); // no photo yet: a plain 404, not an exception

    /// <summary>PUT /api/photos/student/12?name=me.jpg with the image as the raw body. The type is judged from the bytes.</summary>
    [HttpPut("{entity}/{id}")]
    public async Task<IActionResult> Put(string entity, string id, [FromQuery] string? name, CancellationToken ct)
    {
        var (size, mimeType) = await photos.SaveAsync(entity, id, name, await Request.ReadBodyAsync(PhotosService.MaxBytes, ct), ct);
        HttpContext.AuditAs(new { entity, id, size }); // the details, not the image
        return StatusCode(201, new { size, mimeType });
    }

    [HttpDelete("{entity}/{id}")]
    public async Task<IActionResult> Delete(string entity, string id, CancellationToken ct)
    {
        await photos.DeleteAsync(entity, id, ct);
        return Ok(new { ok = true });
    }
}
