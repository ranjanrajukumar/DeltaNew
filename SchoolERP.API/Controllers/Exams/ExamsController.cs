using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Exams;

namespace SchoolERP.API.Controllers;

/// <summary>
/// /api/exams: exams, marks, results and report cards, plus grade setup, the board exam pattern, exam groups, merit lists and
/// revaluation (the Node app's exams/exams.routes.js and examExtras.routes.js). Everyone on the staff reads; admins change.
/// </summary>
[ApiController]
[Route("api/exams")]
public sealed class ExamsController(IExamsService exams, IExamExtrasService extras, ICurrentUser user) : ControllerBase
{
    /* ---------- Grade setup and the board exam pattern ---------- */

    /// <summary>?board= : the board's pass mark and grade bands.</summary>
    [HttpGet("grading")]
    public async Task<IActionResult> Grading([FromQuery] string? board, CancellationToken ct) => Ok(await extras.GradingJsonAsync(board, ct));

    /// <summary>{ passPercent, bands: [{ grade, min }], board?, sourceRef?, changeNote? }: a new version of the grading rule.</summary>
    [HttpPut("grading")]
    [RequireRole("admin")]
    public async Task<IActionResult> SaveGrading([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] GradingRuleRequestDto? request, CancellationToken ct)
    {
        await extras.SaveGradingAsync(request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ classIds?: [] }: gives each class its board's yearly exams and result group.</summary>
    [HttpPost("apply-pattern")]
    [RequireRole("admin")]
    public async Task<IActionResult> ApplyPattern([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamPatternRequestDto? request, CancellationToken ct) =>
        Ok(await extras.ApplyExamPatternAsync(request.OrEmpty(), ct));

    /* ---------- Exam groups ---------- */

    [HttpGet("groups")]
    public async Task<IActionResult> Groups(CancellationToken ct) => Ok(await extras.ListGroupsAsync(ct));

    /// <summary>{ classId, name }</summary>
    [HttpPost("groups")]
    [RequireRole("admin")]
    public async Task<IActionResult> CreateGroup([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamGroupRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await extras.CreateGroupAsync(request.OrEmpty(), ct) });

    [HttpDelete("groups/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> DeleteGroup(int id, CancellationToken ct)
    {
        await extras.DeleteGroupAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>Each student's exam percentages combined by the exams' weights.</summary>
    [HttpGet("groups/{id:int}/results")]
    public async Task<IActionResult> GroupResults(int id, CancellationToken ct) => Ok((await extras.GroupResultsAsync(id, ct)).ToJson());

    /// <summary>{ examId, groupId|null, weight? }</summary>
    [HttpPost("assign")]
    [RequireRole("admin")]
    public async Task<IActionResult> Assign([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamAssignmentRequestDto? request, CancellationToken ct)
    {
        await extras.AssignExamAsync(request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>?examId= or ?groupId=, &amp;limit= : passing students ranked.</summary>
    [HttpGet("merit")]
    public async Task<IActionResult> Merit([FromQuery] string? examId, [FromQuery] string? groupId, [FromQuery] string? limit, CancellationToken ct) =>
        Ok(await extras.MeritListAsync(QueryValue.Id(examId), QueryValue.Id(groupId), Body.AsNumber(limit), ct));

    /* ---------- Revaluation ---------- */

    [HttpGet("revaluations")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Revaluations([FromQuery] string? status, [FromQuery] string? studentId, [FromQuery] string? examId, CancellationToken ct) =>
        Ok(await extras.ListRevaluationsAsync(status, QueryValue.Id(studentId), QueryValue.Id(examId), ct));

    /// <summary>{ examId, studentId, subjectId, reason }</summary>
    [HttpPost("revaluations")]
    [RequireRole("admin")]
    public async Task<IActionResult> RequestRevaluation([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RevaluationRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await extras.RequestRevaluationAsync(request.OrEmpty(), user.Id, ct) });

    /// <summary>{ newMarks, remarks? }: records the corrected mark on the exam.</summary>
    [HttpPost("revaluations/{id:int}/accept")]
    [RequireRole("admin")]
    public async Task<IActionResult> Accept(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RevaluationDecisionRequestDto? request, CancellationToken ct)
    {
        await extras.DecideRevaluationAsync(id, "accepted", request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ remarks }</summary>
    [HttpPost("revaluations/{id:int}/reject")]
    [RequireRole("admin")]
    public async Task<IActionResult> Reject(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RevaluationDecisionRequestDto? request, CancellationToken ct)
    {
        await extras.DecideRevaluationAsync(id, "rejected", request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /* ---------- Exams ---------- */

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await exams.ListAsync(ct));

    /// <summary>{ name, classId, startDate?, endDate?, maxMarks? }</summary>
    [HttpPost]
    [RequireRole("admin")]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await exams.CreateAsync(request.OrEmpty(), ct) });

    /// <summary>{ name?, classId?, startDate?, endDate?, maxMarks? }: only the fields sent change; a blank clears one.</summary>
    [HttpPut("{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamRequestDto? request, CancellationToken ct)
    {
        await exams.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await exams.DeleteAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>The mark-entry grid; a teacher can edit only the subjects assigned to them.</summary>
    [HttpGet("{id:int}/marks")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> Marks(int id, CancellationToken ct) => Ok(await exams.MarkSheetAsync(id, user.Id, user.Role, ct));

    /// <summary>{ records: [{ studentId, subjectId, marks }] } (or theory and practical for split subjects).</summary>
    [HttpPost("{id:int}/marks")]
    [RequireRole("admin", "teacher")]
    public async Task<IActionResult> SaveMarks(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ExamMarksRequestDto? request, CancellationToken ct) =>
        Ok(new { saved = await exams.SaveMarksAsync(id, request.OrEmpty(), user.Id, user.Role, ct) });

    [HttpGet("{id:int}/results")]
    public async Task<IActionResult> Results(int id, CancellationToken ct) => Ok(await exams.ResultsJsonAsync(id, ct));

    [HttpGet("{id:int}/report-card/{studentId:int}")]
    public async Task<IActionResult> ReportCard(int id, int studentId, CancellationToken ct) => Ok(await exams.ReportCardAsync(id, studentId, ct));
}
