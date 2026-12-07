using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Lms;

namespace SchoolERP.API.Controllers;

/// <summary>/api/lms quizzes, attempts and the review of written answers (lms.routes.js).</summary>
[ApiController]
[Route("api/lms/courses/{id:int}/quizzes")]
public sealed class LmsQuizzesController(ILmsQuizService lms) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int id, CancellationToken ct) => Ok(await lms.ListQuizzesAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsQuizRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await lms.SaveQuizAsync(id, request.OrEmpty(), null, ct) });

    [HttpPut("{quizId:int}")]
    public async Task<IActionResult> Update(int id, int quizId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsQuizRequestDto? request, CancellationToken ct)
    {
        await lms.SaveQuizAsync(id, request.OrEmpty(), quizId, ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{quizId:int}")]
    public async Task<IActionResult> Delete(int id, int quizId, CancellationToken ct)
    {
        await lms.DeleteQuizAsync(id, quizId, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("{quizId:int}/attempts")]
    public async Task<IActionResult> Attempts(int id, int quizId, CancellationToken ct) => Ok(await lms.ListAttemptsAsync(id, quizId, ct));

    /// <summary>{ questionScores: { questionId: points }, feedback? }</summary>
    [HttpPut("{quizId:int}/attempts/{attemptId:int}/review")]
    public async Task<IActionResult> Review(
        int id, int quizId, int attemptId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LmsReviewRequestDto? request, CancellationToken ct) =>
        Ok(await lms.ReviewAttemptAsync(id, quizId, attemptId, request.OrEmpty(), ct));
}
