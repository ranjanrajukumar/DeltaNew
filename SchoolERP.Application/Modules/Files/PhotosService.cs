using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Files;

/// <summary>
/// One picture per record. Student and applicant pictures are kept in tblStudentImage; staff photos and the logo in photos.data (the Node app's photos/photos.routes.js). The school logo is entity
/// "school", id 0. Pictures of people are for staff roles only; the logo is shown to everyone signed in.
/// </summary>
public sealed class PhotosService(IPhotoRepository photos, IStudentImageRepository images, IUnitOfWork unitOfWork, ICurrentUser user) : IPhotosService
{
    public const int MaxBytes = 1024 * 1024;
    private static readonly string[] Types = ["image/jpeg", "image/png", "image/webp"];
    private static readonly string[] Viewers = ["admin", "teacher", "accountant"];

    /// <summary>What a photo can belong to: the table its owner lives in (null for the school logo).</summary>
    private static readonly Dictionary<string, (string? Owner, string Label)> Owners = new()
    {
        ["student"] = ("student", "student"),
        ["staff"] = ("staff", "staff member"),
        ["enquiry"] = ("admission", "enquiry"),
        ["student_sign"] = ("student", "student"),
        ["father_photo"] = ("student", "student"),
        ["father_sign"] = ("student", "student"),
        ["mother_photo"] = ("student", "student"),
        ["mother_sign"] = ("student", "student"),
        ["student_thumb"] = ("student", "student"),
        ["adm_student_sign"] = ("admission", "application"),
        ["adm_father_photo"] = ("admission", "application"),
        ["adm_father_sign"] = ("admission", "application"),
        ["adm_mother_photo"] = ("admission", "application"),
        ["adm_mother_sign"] = ("admission", "application"),
        ["adm_student_thumb"] = ("admission", "application"),
        ["school"] = (null, "school"),
    };

    private static (string Entity, int Id, string? Owner, string Label) Resolve(string entity, string id)
    {
        if (!Owners.TryGetValue(entity, out var kind)) throw HttpException.NotFound("Unknown photo owner");
        var n = 0;
        if (kind.Owner is not null && (!int.TryParse(id, out n) || n < 0)) throw HttpException.BadRequest("Invalid id");
        return (entity, n, kind.Owner, kind.Label);
    }

    private void RequireAdmin()
    {
        if (!user.IsInRole("admin")) throw HttpException.Forbidden("Forbidden");
    }

    public async Task<List<int>> WhichHavePhotoAsync(string entity, string? ids, CancellationToken ct = default)
    {
        if (!Owners.TryGetValue(entity, out var kind) || kind.Owner is null) throw HttpException.NotFound("Unknown photo owner");
        if (!user.IsInRole(Viewers)) return [];
        var wanted = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0).Where(n => n > 0).Distinct().Take(200).ToList();
        if (wanted.Count == 0) return [];
        if (StudentImages.PhotoKinds.TryGetValue(entity, out var picture))
            return [.. await images.OwnersWithPictureAsync(picture.Form, picture.Category, wanted, ct)];
        return await photos.EntityIdsWithPhotoAsync(entity, wanted, ct);
    }

    public async Task<FilesService.Download?> ReadAsync(string entity, string id, CancellationToken ct = default)
    {
        var o = Resolve(entity, id);
        if (o.Entity != "school" && !user.IsInRole(Viewers)) throw HttpException.NotFound("No photo");
        if (StudentImages.PhotoKinds.TryGetValue(o.Entity, out var picture))
        {
            var image = await images.PictureAsync(picture.Form, o.Id, picture.Category, ct);
            if (image is null) return null;
            var mime = StudentImages.MimeOf(image.Picture);
            return new FilesService.Download(mime, StudentImages.FileName(picture.Category, mime), image.Picture);
        }
        var row = await photos.GetAsync(o.Entity, o.Id, ct);
        if (row is null) return null;
        return new FilesService.Download(row.MimeType, row.OriginalName ?? "photo", row.Data);
    }

    public async Task<(int Size, string MimeType)> SaveAsync(string entity, string id, string? originalName, byte[] bytes, CancellationToken ct = default)
    {
        var o = Resolve(entity, id);
        RequireAdmin();
        if (bytes.Length == 0) throw HttpException.BadRequest("No file received");
        var mime = FilesService.Sniff(bytes);
        if (mime is null || !Types.Contains(mime)) throw HttpException.BadRequest("The photo must be a JPEG, PNG or WebP image of at most 1 MB");
        if (o.Owner is not null && !await photos.OwnerExistsAsync(o.Owner, o.Id, ct)) throw HttpException.NotFound($"That {o.Label} does not exist");

        if (StudentImages.PhotoKinds.TryGetValue(o.Entity, out var picture))
        {
            images.RemoveRange(await images.ListTrackedAsync(picture.Form, o.Id, [picture.Category], ct));
            images.Add(new StudentImage
            {
                StudentId = o.Id, FormName = picture.Form, Category = picture.Category, Picture = bytes,
                UploadedOn = DateTime.UtcNow, UploadedBy = user.Name,
            });
            await unitOfWork.SaveChangesAsync(ct);
            return (bytes.Length, mime);
        }

        photos.RemoveRange(await photos.ListTrackedAsync(o.Entity, o.Id, ct));
        var name = (originalName ?? "").Trim();
        photos.Add(new Photo
        {
            Entity = o.Entity, EntityId = o.Id, MimeType = mime, Size = bytes.Length,
            OriginalName = name.Length == 0 ? null : name.Length > 120 ? name[..120] : name,
            Data = bytes, UploadedByName = user.Name,
        });
        await unitOfWork.SaveChangesAsync(ct);
        return (bytes.Length, mime);
    }

    public async Task DeleteAsync(string entity, string id, CancellationToken ct = default)
    {
        var o = Resolve(entity, id);
        RequireAdmin();
        if (StudentImages.PhotoKinds.TryGetValue(o.Entity, out var picture))
        {
            var pictures = await images.ListTrackedAsync(picture.Form, o.Id, [picture.Category], ct);
            if (pictures.Count == 0) pictures = await images.LinkedPicturesTrackedAsync(picture.Form, o.Id, picture.Category, ct);
            if (pictures.Count == 0) throw HttpException.NotFound("No photo");
            images.RemoveRange(pictures);
            await unitOfWork.SaveChangesAsync(ct);
            return;
        }
        var rows = await photos.ListTrackedAsync(o.Entity, o.Id, ct);
        if (rows.Count == 0) throw HttpException.NotFound("No photo");
        photos.RemoveRange(rows);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
