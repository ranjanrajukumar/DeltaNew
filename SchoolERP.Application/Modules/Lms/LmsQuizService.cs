using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <inheritdoc cref="ILmsQuizService"/>
public sealed class LmsQuizService(LmsAccess access, ILmsQuizRepository quizzes, IUnitOfWork unitOfWork) : ILmsQuizService
{
    private static readonly string[] Types = ["single_choice", "multiple_choice", "true_false", "short_answer"];

    private static JsonArray Strings(IEnumerable<string> values) => new(values.Select(v => (JsonNode?)JsonValue.Create(v)).ToArray());

    private static JsonNode Num(double value) => LmsRules.IsInteger(value) && Math.Abs(value) < int.MaxValue ? JsonValue.Create((int)value) : JsonValue.Create(value);

    /// <summary>Checks the questions and stores them in a fixed shape per type (the Node app's cleanQuestions).</summary>
    private static JsonArray CleanQuestions(List<LmsQuizQuestionRequestDto?>? input)
    {
        if (input is not { Count: > 0 and <= 50 }) throw HttpException.BadRequest("A quiz needs 1 to 50 questions");
        var rows = new JsonArray();
        var ids = new HashSet<string>();
        var duplicate = false;
        for (var i = 0; i < input.Count; i++)
        {
            var q = input[i] ?? new LmsQuizQuestionRequestDto(null, null, null, null, null, null, null, null);
            var n = i + 1;
            var prompt = (q.Prompt ?? "").Trim();
            var type = string.IsNullOrEmpty(q.Type) ? "single_choice" : q.Type;
            var choices = (q.Choices ?? []).Select(x => (x ?? "").Trim()).ToList();
            var points = q.Points ?? 1;
            if (prompt.Length == 0 || prompt.Length > 500 || !Types.Contains(type))
                throw HttpException.BadRequest($"Question {n} needs a prompt and supported question type");
            if (!double.IsFinite(points) || points <= 0 || points > 1000 || Math.Floor(points * 100 + 0.5) != points * 100)
                throw HttpException.BadRequest($"Question {n} points must be between 0.01 and 1000");
            var id = string.IsNullOrEmpty(q.Id) ? $"q{n}" : q.Id;
            if (!ids.Add(id)) duplicate = true;
            var row = new JsonObject { ["id"] = id, ["type"] = type, ["prompt"] = prompt, ["points"] = Num(points) };
            if (type == "short_answer")
            {
                row["choices"] = new JsonArray();
                row["expectedAnswer"] = LmsRules.Cut((q.ExpectedAnswer ?? "").Trim(), 500);
            }
            else if (type == "true_false")
            {
                var correct = q.CorrectIndex ?? double.NaN;
                if (correct is not (0.0 or 1.0)) throw HttpException.BadRequest($"Question {n} needs a true or false correct answer");
                row["choices"] = Strings(["True", "False"]);
                row["correctIndex"] = (int)correct;
            }
            else
            {
                if (choices.Count < 2 || choices.Count > 6 || choices.Any(x => x.Length == 0 || x.Length > 200))
                    throw HttpException.BadRequest($"Question {n} needs 2–6 non-empty choices");
                row["choices"] = Strings(choices);
                if (type == "multiple_choice")
                {
                    var correct = (q.CorrectIndexes ?? []).Select(x => x ?? 0).Distinct().Order().ToList();
                    if (correct.Count == 0 || correct.Any(x => !LmsRules.IsInteger(x) || x < 0 || x >= choices.Count))
                        throw HttpException.BadRequest($"Question {n} needs at least one correct choice");
                    row["correctIndexes"] = new JsonArray(correct.Select(x => (JsonNode?)JsonValue.Create((int)x)).ToArray());
                }
                else
                {
                    var correct = q.CorrectIndex ?? double.NaN;
                    if (!LmsRules.IsInteger(correct) || correct < 0 || correct >= choices.Count)
                        throw HttpException.BadRequest($"Question {n} needs a valid correct choice");
                    row["correctIndex"] = (int)correct;
                }
            }
            rows.Add(row);
        }
        if (duplicate) throw HttpException.BadRequest("Question identifiers must be unique");
        return rows;
    }

    public async Task<int> SaveQuizAsync(int courseId, LmsQuizRequestDto request, int? id = null, CancellationToken ct = default)
    {
        var course = await access.ManagedCourseAsync(courseId, ct);
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0) throw HttpException.BadRequest("Quiz title is required");
        var maxAttempts = request.MaxAttempts ?? 3;
        if (!LmsRules.IsInteger(maxAttempts) || maxAttempts < 1 || maxAttempts > 10) throw HttpException.BadRequest("Attempts must be between 1 and 10");
        var dueOn = LmsRules.DueDate(request.DueOn);
        var questions = CleanQuestions(request.Questions);

        LmsQuiz row;
        var wasPublished = false;
        if (id is { } qid)
        {
            row = await quizzes.FindInCourseAsync(qid, courseId, ct) ?? throw HttpException.NotFound("Quiz not found");
            var counts = await quizzes.AttemptCountsAsync([qid], ct);
            if (counts.GetValueOrDefault(qid) > 0 && !LmsRules.SameJson(questions, row.Questions))
                throw HttpException.Conflict("This quiz already has attempts; its questions cannot be changed");
            wasPublished = row.Published;
        }
        else
        {
            row = new LmsQuiz { CourseId = courseId };
            quizzes.Add(row);
        }
        row.Title = LmsRules.Cut(title, 160);
        row.Description = LmsRules.CutOrNull(request.Description, 1000);
        row.Questions = questions;
        row.MaxAttempts = (int)maxAttempts;
        row.DueOn = dueOn;
        row.Published = request.Published == true;
        await unitOfWork.SaveChangesAsync(ct);
        if (!wasPublished && row.Published && course.Published)
            await access.NotifyCourseStudentsAsync(courseId, "New LMS quiz", $"{row.Title}{(row.DueOn is { } d ? $" · due {d:yyyy-MM-dd}" : "")}", ct);
        return row.Id;
    }

    public async Task<List<LmsQuizListItemDto>> ListQuizzesAsync(int courseId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var rows = await quizzes.ListForCourseAsync(courseId, false, ct);
        var counts = await quizzes.AttemptCountsAsync(rows.Select(q => q.Id).ToList(), ct);
        return rows.Select(q => new LmsQuizListItemDto(q.Id, q.Title, q.Description, q.Questions, q.DueOn, q.MaxAttempts, q.Published,
            counts.GetValueOrDefault(q.Id))).ToList();
    }

    public async Task DeleteQuizAsync(int courseId, int id, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct);
        var q = await quizzes.FindInCourseAsync(id, courseId, ct) ?? throw HttpException.NotFound("Quiz not found");
        quizzes.Remove(q);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>The points an objective answer earns automatically (a written answer earns none until reviewed).</summary>
    private static double Automatic(JsonObject q, JsonNode? answers)
    {
        var type = LmsRules.Text(q["type"]);
        if (type == "short_answer") return 0;
        var correct = type == "multiple_choice" ? q["correctIndexes"] : q["correctIndex"];
        return LmsRules.SameJson(LmsRules.Prop(answers, LmsRules.Text(q["id"])), correct) ? LmsRules.Points(q) : 0;
    }

    public async Task<List<LmsQuizAttemptDto>> ListAttemptsAsync(int courseId, int quizId, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct, "You cannot review this course");
        var quiz = await quizzes.GetInCourseAsync(quizId, courseId, ct) ?? throw HttpException.NotFound("Quiz not found");
        var questions = LmsRules.Questions(quiz.Questions);
        return (await quizzes.AttemptsWithStudentAsync(quizId, ct)).Select(a => new LmsQuizAttemptDto(
            a.Id, a.StudentId, $"{a.Student!.FirstName} {a.Student.LastName}", a.Student.AdmissionNo, a.CompletedAt, (double)a.Score,
            (double)a.MaxScore, a.ReviewStatus, a.Feedback,
            questions.Select(q =>
            {
                var type = LmsRules.Text(q["type"]);
                var id = LmsRules.Text(q["id"]);
                var given = LmsRules.Prop(a.QuestionScores, id);
                return new LmsQuizAttemptQuestionDto(
                    id, string.IsNullOrEmpty(type) ? "single_choice" : type, LmsRules.Text(q["prompt"]), LmsRules.Points(q),
                    LmsRules.Prop(a.Answers, id), q["choices"],
                    type == "short_answer" ? null : q["correctIndex"],
                    type == "multiple_choice" ? q["correctIndexes"] : null,
                    given is not null ? LmsRules.Number(given) : Automatic(q, a.Answers));
            }).ToList())).ToList();
    }

    public async Task<LmsReviewResultDto> ReviewAttemptAsync(int courseId, int quizId, int attemptId, LmsReviewRequestDto request, CancellationToken ct = default)
    {
        await access.ManagedCourseAsync(courseId, ct, "You cannot review this course");
        var quiz = await quizzes.GetInCourseAsync(quizId, courseId, ct);
        var attempt = await quizzes.FindAttemptAsync(attemptId, quizId, ct);
        if (quiz is null || attempt is null) throw HttpException.NotFound("Quiz attempt not found");
        var scores = request.QuestionScores ?? [];
        double total = 0;
        var clean = new JsonObject();
        foreach (var q in LmsRules.Questions(quiz.Questions))
        {
            var id = LmsRules.Text(q["id"]) ?? "";
            var points = LmsRules.Points(q);
            var awarded = LmsRules.Text(q["type"]) == "short_answer" ? scores.GetValueOrDefault(id) ?? 0 : Automatic(q, attempt.Answers);
            if (!double.IsFinite(awarded) || awarded < 0 || awarded > points)
                throw HttpException.BadRequest($"Score for “{LmsRules.Text(q["prompt"])}” must be between 0 and {LmsRules.JsNumber(points)}");
            clean[id] = Num(awarded);
            total += awarded;
        }
        attempt.Score = (decimal)total;
        attempt.QuestionScores = clean;
        attempt.Feedback = LmsRules.CutOrNull((request.Feedback ?? "").Trim(), 1000);
        attempt.ReviewStatus = "reviewed";
        await unitOfWork.SaveChangesAsync(ct);
        var feedback = attempt.Feedback is null ? "" : $" · {LmsRules.Cut(attempt.Feedback, 160)}";
        await access.NotifyFamilyAsync(attempt.StudentId, "LMS quiz reviewed",
            $"{quiz.Title}: {LmsRules.JsNumber(total)}/{LmsRules.DecimalText(attempt.MaxScore)}{feedback}", ct);
        return new LmsReviewResultDto(true, total, (double)attempt.MaxScore);
    }
}
