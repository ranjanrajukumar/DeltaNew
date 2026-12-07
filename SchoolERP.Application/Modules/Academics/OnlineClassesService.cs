using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Contracts.DTOs.Academics;
using SchoolERP.Domain.Entities;
using SchoolERP.Application.Interfaces.Services;

namespace SchoolERP.Application.Modules.Academics;

/// <summary>
/// Live classes over a video link, scheduled by admins and teachers (the Node app's academics/onlineClasses.routes.js).
/// Students see theirs through the portal.
/// </summary>
public sealed partial class OnlineClassesService(IOnlineClassRepository onlineClasses, IUnitOfWork unitOfWork, ICurrentUser user) : IOnlineClassService
{
    public static JsonObject Shape(OnlineClass c) => new()
    {
        ["id"] = c.Id,
        ["title"] = c.Title,
        ["classId"] = c.ClassId,
        ["className"] = c.SchoolClass is { } s ? $"{s.Name}-{s.Section}" : null,
        ["subjectId"] = c.SubjectId,
        ["subjectName"] = c.Subject?.Name,
        ["classDate"] = c.ClassDate.ToString("yyyy-MM-dd"),
        ["startTime"] = c.StartTime,
        ["endTime"] = c.EndTime,
        ["link"] = c.Link,
        ["teacherName"] = c.TeacherName,
        ["notes"] = c.Notes,
    };

    /// <summary>Upcoming first for "upcoming", newest first for "past"; at most 300.</summary>
    public async Task<List<JsonObject>> ListAsync(int? classId, string? when, CancellationToken ct = default)
    {
        return (await onlineClasses.ListAsync(classId, when, Clock.Today(), ct)).Select(Shape).ToList();
    }

    /// <summary>Trimmed text; blank is null.</summary>
    private static string? Text(string? value) => value?.Trim() is { Length: > 0 } t ? t : null;

    /// <summary>
    /// The Node app's clean(): text is trimmed and blank text is null; then title, class, date, start time and link are
    /// required and checked. Copies the clean values onto the row.
    /// </summary>
    private async Task CleanIntoAsync(OnlineClassRequestDto r, OnlineClass row, CancellationToken ct)
    {
        var title = Text(r.Title);
        if (title is null) throw HttpException.BadRequest("Title is required");
        if (title.Length > 160) throw HttpException.BadRequest("Title must be 160 characters or fewer");
        if (r.ClassId is not { } classId || classId == 0 || !await onlineClasses.ClassExistsAsync(classId, ct))
            throw HttpException.BadRequest("Choose the class this is for");
        if (r.SubjectId is { } subjectId && subjectId != 0 && !await onlineClasses.SubjectExistsAsync(subjectId, ct))
            throw HttpException.BadRequest("That subject does not exist");
        if (r.ClassDate is not { } date) throw HttpException.BadRequest("Date is required");
        var start = Text(r.StartTime);
        if (start is null || !Time().IsMatch(start)) throw HttpException.BadRequest("Start time must look like 14:30");
        var end = Text(r.EndTime);
        if (end is not null && (!Time().IsMatch(end) || string.CompareOrdinal(end, start) <= 0))
            throw HttpException.BadRequest("End time must look like 15:15 and be after the start time");
        var link = Text(r.Link);
        if (link is null) throw HttpException.BadRequest("The joining link is required");
        if (!HttpLink().IsMatch(link) || link.Length > 500)
            throw HttpException.BadRequest("The joining link must be a web address starting with http:// or https://");
        var notes = Text(r.Notes);
        if (notes is { Length: > 500 }) throw HttpException.BadRequest("Notes must be 500 characters or fewer");

        row.Title = title;
        row.ClassId = classId;
        row.SubjectId = r.SubjectId is 0 ? null : r.SubjectId;
        row.ClassDate = date;
        row.StartTime = start;
        row.EndTime = end;
        row.Link = link;
        row.TeacherName = Text(r.TeacherName);
        row.Notes = notes;
    }

    public async Task<int> CreateAsync(OnlineClassRequestDto request, CancellationToken ct = default)
    {
        var row = new OnlineClass();
        await CleanIntoAsync(request with { TeacherName = request.TeacherName ?? user.Name }, row, ct);
        onlineClasses.Add(row);
        await unitOfWork.SaveChangesAsync(ct);
        return row.Id;
    }

    /// <summary>{ ...row, ...request }: a field left out keeps its saved value.</summary>
    public async Task UpdateAsync(int id, OnlineClassRequestDto request, CancellationToken ct = default)
    {
        var row = await onlineClasses.FindAsync(id, ct) ?? throw HttpException.NotFound("Online class not found");
        var merged = new OnlineClassRequestDto(
            request.Title ?? row.Title, request.ClassId ?? row.ClassId, request.SubjectId ?? row.SubjectId, request.ClassDate ?? row.ClassDate,
            request.StartTime ?? row.StartTime, request.EndTime ?? row.EndTime, request.Link ?? row.Link,
            request.TeacherName ?? row.TeacherName, request.Notes ?? row.Notes);
        await CleanIntoAsync(merged, row, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var row = await onlineClasses.FindAsync(id, ct) ?? throw HttpException.NotFound("Online class not found");
        onlineClasses.Remove(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    [GeneratedRegex("^([01][0-9]|2[0-3]):[0-5][0-9]$")]
    private static partial Regex Time();

    [GeneratedRegex(@"^https?://\S+$", RegexOptions.IgnoreCase)]
    private static partial Regex HttpLink();
}
