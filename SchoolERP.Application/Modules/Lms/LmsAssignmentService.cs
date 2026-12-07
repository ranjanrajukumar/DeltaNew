using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <inheritdoc cref="ILmsAssignmentService"/>
public sealed class LmsAssignmentService(
    LmsAccess access, ILmsCourseRepository courses, ILmsAssignmentRepository assignments, LmsFileStore files, ICurrentUser user,
    IUnitOfWork unitOfWork) : ILmsAssignmentService
{
    private static string DueSuffix(DateOnly? dueOn) => dueOn is { } d ? $" · due {d:yyyy-MM-dd}" : "";

    public async Task<List<JsonObject>> ListAssignmentsAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var rows = await assignments.ListForCourseAsync(courseId, false, ct);
        var ids = rows.Select(a => a.Id).ToList();
        var total = await assignments.SubmissionCountsAsync(ids, false, ct);
        var graded = await assignments.SubmissionCountsAsync(ids, true, ct);
        return rows.Select(a =>
        {
            var row = JsonDefaults.ToJsonObject(a);
            row["submissions"] = total.GetValueOrDefault(a.Id);
            row["graded"] = graded.GetValueOrDefault(a.Id);
            return row;
        }).ToList();
    }

    public async Task<int> SaveAssignmentAsync(int courseId, LmsAssignmentRequestDto request, int? id = null, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0) throw HttpException.BadRequest("Assignment title is required");
        var maxScore = request.MaxScore ?? 100;
        if (!LmsRules.IsInteger(maxScore) || maxScore < 1 || maxScore > 10000) throw HttpException.BadRequest("Maximum score must be between 1 and 10000");
        var dueOn = LmsRules.DueDate(request.DueOn);

        LmsAssignment assignment;
        var wasPublished = false;
        if (id is { } aid)
        {
            assignment = await assignments.FindInCourseAsync(aid, courseId, ct) ?? throw HttpException.NotFound("Assignment not found");
            var top = await assignments.TopScoreAsync(aid, ct);
            if (top is { } t && t > (decimal)maxScore)
                throw HttpException.Conflict($"A submitted score ({LmsRules.JsNumber((double)t)}) is higher than this maximum");
            wasPublished = assignment.Published;
        }
        else
        {
            assignment = new LmsAssignment { CourseId = courseId };
            assignments.Add(assignment);
        }
        assignment.Title = LmsRules.Cut(title, 160);
        assignment.Instructions = LmsRules.CutOrNull(request.Instructions, 12000);
        assignment.DueOn = dueOn;
        assignment.MaxScore = (int)maxScore;
        assignment.Published = request.Published == true;
        await unitOfWork.SaveChangesAsync(ct);
        if (!wasPublished && assignment.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS assignment", $"{assignment.Title}{DueSuffix(assignment.DueOn)}", ct);
        return assignment.Id;
    }

    public async Task DeleteAssignmentAsync(int courseId, int id, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var row = await assignments.FindInCourseAsync(id, courseId, ct) ?? throw HttpException.NotFound("Assignment not found");
        var keys = await unitOfWork.InTransactionAsync(async () =>
        {
            var found = new List<string?>();
            foreach (var s in await assignments.SubmissionsWithFilesAsync(id, null, ct)) { found.Add(s.AttachmentKey); s.AttachmentKey = null; }
            await unitOfWork.SaveChangesAsync(ct);
            unitOfWork.ClearTracking(); // the loaded submissions would block the delete; the soft-delete rules cascade to them
            assignments.Remove(await assignments.FindInCourseAsync(id, courseId, ct) ?? row);
            await unitOfWork.SaveChangesAsync(ct);
            return found;
        }, ct);
        foreach (var key in keys) await files.RemoveAsync(key, ct);
    }

    public async Task<LmsSubmissionsDto> ListSubmissionsAsync(int courseId, int assignmentId, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var assignment = await assignments.GetInCourseAsync(assignmentId, courseId, ct) ?? throw HttpException.NotFound("Assignment not found");
        var enrolledIds = await courses.ActiveEnrollmentStudentIdsAsync(courseId, ct);
        var students = await courses.ActiveStudentsAsync(enrolledIds, course.ClassId, ct);
        var byStudent = (await assignments.SubmissionsAsync(null, [assignmentId], ct)).GroupBy(s => s.StudentId).ToDictionary(g => g.Key, g => g.First());
        return new LmsSubmissionsDto(
            new LmsSubmissionsAssignmentDto(assignment.Id, assignment.Title, assignment.DueOn, assignment.MaxScore),
            students.Select(s =>
            {
                var name = $"{s.FirstName} {s.LastName}";
                if (!byStudent.TryGetValue(s.Id, out var x))
                    return new LmsSubmissionRowDto(s.Id, s.AdmissionNo, name, null, null, null, null, null, false, null, null, null);
                var late = assignment.DueOn is { } due && LmsRules.UtcDay(x.SubmittedAt) > due;
                return new LmsSubmissionRowDto(s.Id, s.AdmissionNo, name, x.Response, x.ResourceUrl, x.AttachmentName, x.AttachmentSize, x.SubmittedAt,
                    late, LmsRules.DecimalText(x.Score), x.Feedback, x.GradedAt);
            }).ToList());
    }

    public async Task GradeSubmissionAsync(int courseId, int assignmentId, int studentId, LmsGradeRequestDto request, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var assignment = await assignments.GetInCourseAsync(assignmentId, courseId, ct) ?? throw HttpException.NotFound("Assignment not found");
        var row = await assignments.FindSubmissionAsync(assignmentId, studentId, ct) ?? throw HttpException.NotFound("Submission not found");
        if (request.Score is not { } score || !double.IsFinite(score) || score < 0 || score > assignment.MaxScore)
            throw HttpException.BadRequest($"Score must be between 0 and {assignment.MaxScore}");
        row.Score = (decimal)score;
        row.Feedback = LmsRules.CutOrNull(request.Feedback, 1000);
        row.GradedAt = DateTime.UtcNow;
        row.GradedByName = user.Name;
        await unitOfWork.SaveChangesAsync(ct);
        var feedback = row.Feedback is null ? "" : $" · {LmsRules.Cut(row.Feedback, 160)}";
        await access.NotifyFamilyAsync(row.StudentId, "LMS assignment graded",
            $"{assignment.Title}: {LmsRules.JsNumber(score)}/{assignment.MaxScore}{feedback}", ct);
    }

    public async Task<FilesService.Download> ReadSubmissionFileAsync(int courseId, int assignmentId, int studentId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct, "You cannot review this course");
        if (await assignments.GetInCourseAsync(assignmentId, courseId, ct) is null) throw HttpException.NotFound("Assignment not found");
        var row = await assignments.GetSubmissionAsync(assignmentId, studentId, ct);
        var bytes = row is null ? null : await access.ReadAttachmentAsync(row.AttachmentKey, row.AttachmentData, ct);
        if (bytes is null) throw HttpException.NotFound("No file was submitted");
        return new FilesService.Download(row!.AttachmentMime ?? "application/octet-stream", row.AttachmentName ?? "file", bytes);
    }
}
