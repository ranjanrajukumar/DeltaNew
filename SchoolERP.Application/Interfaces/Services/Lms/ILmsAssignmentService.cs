using System.Text.Json.Nodes;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Course assignments for staff (lms.service.js): assignments, the class's submissions, grading and submitted files.</summary>
public interface ILmsAssignmentService
{
    Task<List<JsonObject>> ListAssignmentsAsync(int courseId, CancellationToken ct = default);

    /// <summary>Creates an assignment, or updates <paramref name="id"/> (the maximum cannot drop below a score already given).</summary>
    Task<int> SaveAssignmentAsync(int courseId, LmsAssignmentRequestDto request, int? id = null, CancellationToken ct = default);
    Task DeleteAssignmentAsync(int courseId, int id, CancellationToken ct = default);
    Task<LmsSubmissionsDto> ListSubmissionsAsync(int courseId, int assignmentId, CancellationToken ct = default);
    Task GradeSubmissionAsync(int courseId, int assignmentId, int studentId, LmsGradeRequestDto request, CancellationToken ct = default);
    Task<FilesService.Download> ReadSubmissionFileAsync(int courseId, int assignmentId, int studentId, CancellationToken ct = default);
}
