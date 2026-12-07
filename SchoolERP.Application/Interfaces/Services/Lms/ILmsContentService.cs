using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Course content for staff (lms.service.js): lessons and their attached document, the ordered parts of a lesson (text, video link,
/// web link, file) and the course's Content Library of materials. Uploaded files are type-checked from their bytes (25 MB at most).
/// </summary>
public interface ILmsContentService
{
    Task<List<LmsLessonDto>> ListLessonsAsync(int courseId, CancellationToken ct = default);
    Task<int> SaveLessonAsync(int courseId, LmsLessonRequestDto request, int? lessonId = null, CancellationToken ct = default);
    Task DeleteLessonAsync(int courseId, int lessonId, CancellationToken ct = default);
    Task<LmsUploadResultDto> UploadLessonFileAsync(int courseId, int lessonId, byte[] bytes, string? name, CancellationToken ct = default);
    Task<FilesService.Download> ReadLessonFileAsync(int courseId, int lessonId, CancellationToken ct = default);

    Task<List<LmsPartDto>> ListPartsAsync(int courseId, int lessonId, CancellationToken ct = default);
    Task<int> SavePartAsync(int courseId, int lessonId, LmsPartRequestDto request, int? partId = null, CancellationToken ct = default);
    Task DeletePartAsync(int courseId, int lessonId, int partId, CancellationToken ct = default);
    Task<LmsUploadResultDto> UploadPartFileAsync(int courseId, int lessonId, int partId, byte[] bytes, string? name, CancellationToken ct = default);
    Task<FilesService.Download> ReadPartFileAsync(int courseId, int lessonId, int partId, CancellationToken ct = default);

    Task<List<LmsMaterialDto>> ListMaterialsAsync(int courseId, CancellationToken ct = default);
    Task<int> SaveMaterialAsync(int courseId, LmsMaterialRequestDto request, int? materialId = null, CancellationToken ct = default);
    Task DeleteMaterialAsync(int courseId, int materialId, CancellationToken ct = default);
    Task<LmsUploadResultDto> UploadMaterialFileAsync(int courseId, int materialId, byte[] bytes, string? name, CancellationToken ct = default);
    Task<FilesService.Download> ReadMaterialFileAsync(int courseId, int materialId, CancellationToken ct = default);
}
