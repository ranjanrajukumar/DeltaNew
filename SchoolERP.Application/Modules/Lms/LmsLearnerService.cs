using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Lms;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Lms;

/// <inheritdoc cref="ILmsLearnerService"/>
public sealed class LmsLearnerService(
    LmsAccess access, ILmsCourseRepository courses, ILmsModuleRepository modules, ILmsLessonRepository lessons, ILmsMaterialRepository materials,
    ILmsAssignmentRepository assignments, ILmsQuizRepository quizzes, ISettingsReader settings, LmsFileStore files, IUnitOfWork unitOfWork)
    : ILmsLearnerService
{
    private static readonly string[] Uploadable = ["application/pdf", "image/jpeg", "image/png", "image/webp"];

    private static FilesService.Download Download(string? mime, string? name, byte[] bytes) =>
        new(mime ?? "application/octet-stream", name ?? "file", bytes);

    // ---------------------------------------------------------------- the student's courses

    public async Task<List<LmsStudentCourseDto>> CoursesAsync(Student student, CancellationToken ct = default)
    {
        var enrolled = await courses.ActiveEnrollmentCourseIdsAsync(student.Id, ct);
        if (enrolled.Count == 0) return [];
        var rows = await courses.PublishedForLearnerAsync(enrolled, student.ClassId, ct);
        var schoolName = rows.Any(c => c.CertificateEnabled) ? await settings.GetStringAsync("school.name", ct) : null;
        var today = Clock.Today();
        var output = new List<LmsStudentCourseDto>();
        foreach (var course in rows)
        {
            var publishedModules = await modules.PublishedIdsAsync(course.Id, ct);
            var lessonRows = LmsShapes.InReadingOrder(await lessons.PublishedForLearnerAsync(course.Id, publishedModules, ct));
            var lessonIds = lessonRows.Select(l => l.Id).ToList();
            var progress = (await lessons.ProgressAsync([student.Id], lessonIds, ct)).GroupBy(p => p.LessonId).ToDictionary(g => g.Key, g => g.First());
            var parts = await lessons.PublishedPartsAsync(lessonIds, ct);
            var materialRows = (await materials.ListForCourseAsync(course.Id, true, ct)).Select(LmsShapes.Material).ToList();
            var studentLessons = lessonRows.Select(l => LmsShapes.StudentLesson(
                l, parts.Where(p => p.LessonId == l.Id).Select(LmsShapes.Part).ToList(), progress.GetValueOrDefault(l.Id))).ToList();
            var assignmentRows = await assignments.ListForCourseAsync(course.Id, true, ct);
            var submissions = (await assignments.SubmissionsAsync([student.Id], assignmentRows.Select(a => a.Id).ToList(), ct))
                .GroupBy(s => s.AssignmentId).ToDictionary(g => g.Key, g => g.First());
            var quizRows = await quizzes.ListForCourseAsync(course.Id, true, ct);
            var announcements = await courses.AnnouncementsAsync(course.Id, true, ct);
            var attempts = await quizzes.AttemptsAsync([student.Id], quizRows.Select(q => q.Id).ToList(), ct);

            var completed = studentLessons.Count(l => l.CompletedAt is not null);
            var earned = studentLessons.Count > 0 && completed == studentLessons.Count;
            var certificate = course.CertificateEnabled
                ? new LmsCertificateDto(earned,
                    earned ? LmsRules.UtcDay(studentLessons.Max(l => l.CompletedAt!.Value)).ToString("yyyy-MM-dd") : null,
                    $"{student.FirstName} {student.LastName}", student.AdmissionNo, schoolName)
                : null;
            var status = studentLessons.Count == 0 || !studentLessons.Any(l => l.ViewedAt is not null || l.CompletedAt is not null) ? "Not started"
                : completed == studentLessons.Count ? "Completed" : "In progress";

            output.Add(new LmsStudentCourseDto(
                course.Id, course.ClassId, course.SubjectId, course.Title, course.Description, LmsShapes.ReadTags(course.Tags), course.CertificateEnabled,
                course.BannerImage, course.Published, LmsShapes.ClassName(course), course.Subject?.Name, course.CreatedByName, certificate,
                studentLessons, materialRows, completed, studentLessons.Count, status,
                studentLessons.Count > 0 ? (int)Js.Round(completed * 100.0 / studentLessons.Count) : 0,
                assignmentRows.Select(a => StudentAssignment(a, submissions.GetValueOrDefault(a.Id), today)).ToList(),
                quizRows.Select(q => StudentQuiz(q, attempts.Where(x => x.QuizId == q.Id).ToList(), today)).ToList(),
                announcements.Select(a => JsonDefaults.ToJsonObject(a)).ToList()));
        }
        return output;
    }

    private static LmsStudentAssignmentDto StudentAssignment(LmsAssignment a, LmsSubmission? s, DateOnly today) => new(
        a.Id, a.Title, a.Instructions, a.DueOn, a.MaxScore, s is null && a.DueOn is { } due && due < today,
        s is null ? null : new LmsStudentSubmissionDto(
            s.Response, s.ResourceUrl, s.AttachmentName, s.AttachmentSize, s.SubmittedAt,
            a.DueOn is { } d && LmsRules.UtcDay(s.SubmittedAt) > d, LmsRules.DecimalText(s.Score), s.Feedback, s.GradedAt));

    private static LmsStudentQuizDto StudentQuiz(LmsQuiz q, List<LmsQuizAttempt> mine, DateOnly today)
    {
        var questions = LmsRules.Questions(q.Questions);
        var latest = mine.FirstOrDefault(); // highest attempt number first
        LmsLatestAttemptDto? latestDto = null;
        if (latest is not null)
        {
            var results = questions.Select(question =>
            {
                var id = LmsRules.Text(question["id"]);
                var answer = LmsRules.Prop(latest.Answers, id);
                var type = LmsRules.QuestionType(question);
                bool? correct = type switch
                {
                    "short_answer" => null,
                    "multiple_choice" => LmsRules.SameJson(answer, question["correctIndexes"]),
                    _ => LmsRules.Number(answer) == LmsRules.Number(question["correctIndex"]),
                };
                var correctAnswer = type switch
                {
                    "short_answer" => null,
                    "multiple_choice" => question["correctIndexes"],
                    _ => question["correctIndex"],
                };
                var given = LmsRules.Prop(latest.QuestionScores, id);
                var awarded = given is not null ? LmsRules.Number(given) : correct == true ? LmsRules.Points(question) : 0;
                return new LmsAttemptResultDto(id, type, LmsRules.Text(question["prompt"]), answer, LmsRules.Points(question), correctAnswer, correct, awarded);
            }).ToList();
            latestDto = new LmsLatestAttemptDto((double)latest.Score, (double)latest.MaxScore, latest.ReviewStatus, latest.Feedback, latest.CompletedAt, results);
        }
        return new LmsStudentQuizDto(
            q.Id, q.Title, q.Description, q.DueOn, q.DueOn is { } due && due < today && mine.Count < q.MaxAttempts, q.MaxAttempts, mine.Count,
            mine.Count > 0 ? mine.Max(a => (double)a.Score) : null, LmsRules.QuizMaxScore(q.Questions),
            questions.Select(x => new LmsQuizQuestionViewDto(LmsRules.Text(x["id"]), LmsRules.QuestionType(x), LmsRules.Text(x["prompt"]), x["choices"])).ToList(),
            latestDto);
    }

    /// <summary>One list across the courses, each item with its course title and subject (portal.lms.routes.js).</summary>
    private static List<JsonObject> Flatten<T>(IEnumerable<LmsStudentCourseDto> list, Func<LmsStudentCourseDto, IEnumerable<T>> items) where T : notnull =>
        list.SelectMany(course => items(course).Select(item =>
        {
            var row = item is JsonObject o ? (JsonObject)o.DeepClone() : JsonDefaults.ToJsonObject(item);
            row["courseTitle"] = course.Title;
            row["subjectName"] = course.SubjectName;
            return row;
        })).ToList();

    public async Task<List<JsonObject>> AnnouncementsAsync(Student student, CancellationToken ct = default) =>
        Flatten(await CoursesAsync(student, ct), c => c.Announcements);

    public async Task<List<JsonObject>> LessonsAsync(Student student, CancellationToken ct = default) =>
        Flatten(await CoursesAsync(student, ct), c => c.Lessons);

    public async Task<List<JsonObject>> AssignmentsAsync(Student student, CancellationToken ct = default) =>
        Flatten(await CoursesAsync(student, ct), c => c.Assignments);

    public async Task<List<JsonObject>> QuizzesAsync(Student student, CancellationToken ct = default) =>
        Flatten(await CoursesAsync(student, ct), c => c.Quizzes);

    // ---------------------------------------------------------------- lessons

    /// <summary>A published lesson the student may open (enrolled, and its module published if it has one); 404 "Lesson not found" otherwise.</summary>
    private async Task<LmsLesson> LessonForAsync(Student student, int lessonId, CancellationToken ct)
    {
        var lesson = await lessons.LearnerLessonAsync(lessonId, student.ClassId, ct) ?? throw HttpException.NotFound("Lesson not found");
        if (!await access.IsEnrolledAsync(student, lesson.CourseId, ct)) throw HttpException.NotFound("Lesson not found");
        if (lesson.ModuleId is { } moduleId && !await modules.PublishedInCourseAsync(moduleId, lesson.CourseId, ct))
            throw HttpException.NotFound("Lesson not found");
        return lesson;
    }

    public async Task<FilesService.Download> ReadLessonFileAsync(Student student, int lessonId, CancellationToken ct = default)
    {
        var row = await LessonForAsync(student, lessonId, ct);
        var bytes = await access.ReadAttachmentAsync(row.AttachmentKey, row.AttachmentData, ct) ?? throw HttpException.NotFound("Lesson document not found");
        return Download(row.AttachmentMime, row.AttachmentName, bytes);
    }

    public async Task<FilesService.Download> ReadPartFileAsync(Student student, int partId, CancellationToken ct = default)
    {
        var row = await lessons.LearnerFilePartAsync(partId, student.ClassId, ct);
        if (row is null || !await access.IsEnrolledAsync(student, row.CourseId, ct)) throw HttpException.NotFound("Lesson file not found");
        if (row.LmsLesson?.ModuleId is { } moduleId && !await modules.PublishedInCourseAsync(moduleId, row.CourseId, ct))
            throw HttpException.NotFound("Lesson file not found");
        var bytes = !string.IsNullOrEmpty(row.AttachmentKey) ? await files.GetAsync(row.AttachmentKey, ct) : null;
        if (bytes is null) throw HttpException.NotFound("Lesson file not found");
        return Download(row.AttachmentMime, row.AttachmentName, bytes);
    }

    public async Task<FilesService.Download> ReadMaterialFileAsync(Student student, int materialId, CancellationToken ct = default)
    {
        var row = await materials.LearnerFileAsync(materialId, student.ClassId, ct);
        if (row is null || !await access.IsEnrolledAsync(student, row.CourseId, ct)) throw HttpException.NotFound("Material file not found");
        var bytes = !string.IsNullOrEmpty(row.AttachmentKey) ? await files.GetAsync(row.AttachmentKey, ct) : null;
        if (bytes is null) throw HttpException.NotFound("Material file not found");
        return Download(row.AttachmentMime, row.AttachmentName, bytes);
    }

    public async Task CompleteLessonAsync(Student student, int lessonId, CancellationToken ct = default)
    {
        await LessonForAsync(student, lessonId, ct);
        var now = DateTime.UtcNow;
        var progress = await lessons.FindProgressAsync(student.Id, lessonId, ct);
        if (progress is null)
            lessons.AddProgress(new LmsProgress { StudentId = student.Id, LessonId = lessonId, ViewedAt = now, ViewCount = 1, CompletedAt = now });
        else
        {
            progress.CompletedAt ??= now;
            if (progress.ViewedAt is null)
            {
                progress.ViewedAt = now;
                progress.ViewCount = 1;
            }
        }
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<LmsViewResultDto> RecordLessonViewAsync(Student student, int lessonId, CancellationToken ct = default)
    {
        await LessonForAsync(student, lessonId, ct);
        var progress = await lessons.FindProgressAsync(student.Id, lessonId, ct);
        var viewCount = 1;
        if (progress is null)
            lessons.AddProgress(new LmsProgress { StudentId = student.Id, LessonId = lessonId, ViewedAt = DateTime.UtcNow, ViewCount = 1 });
        else if (progress.ViewedAt is not null)
        {
            viewCount = progress.ViewCount + 1;
            progress.ViewCount = viewCount;
        }
        else
        {
            progress.ViewedAt = DateTime.UtcNow;
            progress.ViewCount = 1;
        }
        await unitOfWork.SaveChangesAsync(ct);
        return new LmsViewResultDto(true, viewCount);
    }

    // ---------------------------------------------------------------- assignments

    /// <summary>A published assignment of a published course of the student's class that they are enrolled in; 404 otherwise.</summary>
    private async Task<LmsAssignment> AssignmentForAsync(Student student, int assignmentId, CancellationToken ct)
    {
        var a = await assignments.GetWithCourseAsync(assignmentId, ct);
        if (a is null || !a.Published || a.LmsCourse is not { Published: true } course || course.ClassId != student.ClassId)
            throw HttpException.NotFound("Assignment not found");
        if (!await access.IsEnrolledAsync(student, a.CourseId, ct)) throw HttpException.NotFound("Assignment not found");
        return a;
    }

    public async Task SubmitAssignmentAsync(Student student, int assignmentId, LmsSubmitRequestDto request, CancellationToken ct = default)
    {
        await AssignmentForAsync(student, assignmentId, ct);
        var response = (request.Response ?? "").Trim();
        var resourceUrl = LmsRules.SafeUrl(request.ResourceUrl, "Submission link");
        var existing = await assignments.FindSubmissionAsync(assignmentId, student.Id, ct);
        if (existing?.GradedAt is not null) throw HttpException.Conflict("This assignment has already been graded and can no longer be changed");
        if (response.Length == 0 && resourceUrl is null && string.IsNullOrEmpty(existing?.AttachmentName))
            throw HttpException.BadRequest("Write a response, provide a work link or attach a file");
        var row = existing ?? new LmsSubmission { AssignmentId = assignmentId, StudentId = student.Id };
        row.Response = response.Length > 0 ? LmsRules.Cut(response, 12000) : "(Link submission)";
        row.ResourceUrl = resourceUrl;
        row.SubmittedAt = DateTime.UtcNow;
        if (existing is null) assignments.AddSubmission(row);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<LmsUploadResultDto> UploadAssignmentFileAsync(Student student, int assignmentId, byte[] bytes, string? name, CancellationToken ct = default)
    {
        await AssignmentForAsync(student, assignmentId, ct);
        if (bytes.Length == 0) throw HttpException.BadRequest("Choose a file to upload");
        if (bytes.Length > FilesService.MaxBytes) throw HttpException.BadRequest($"File is larger than {FilesService.MaxBytes / 1024 / 1024} MB");
        var mime = FilesService.Sniff(bytes);
        if (mime is null || !Uploadable.Contains(mime)) throw HttpException.BadRequest("Only PDF, JPEG, PNG or WebP files are allowed");
        var existing = await assignments.FindSubmissionAsync(assignmentId, student.Id, ct);
        if (existing?.GradedAt is not null) throw HttpException.Conflict("This assignment has already been graded and can no longer be changed");
        var fileName = LmsRules.Cut(string.IsNullOrEmpty(name) ? "submission" : name, 255);
        var oldKey = existing?.AttachmentKey;
        var key = await files.PutAsync(bytes, ct);
        try
        {
            var row = existing ?? new LmsSubmission { AssignmentId = assignmentId, StudentId = student.Id, Response = "File submission" };
            row.AttachmentData = null;
            row.AttachmentKey = key;
            row.AttachmentName = fileName;
            row.AttachmentMime = mime;
            row.AttachmentSize = bytes.Length;
            row.SubmittedAt = DateTime.UtcNow;
            if (existing is null) assignments.AddSubmission(row);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch
        {
            await files.RemoveAsync(key, ct);
            throw;
        }
        if (oldKey is not null) await files.RemoveAsync(oldKey, ct);
        return new LmsUploadResultDto(true, fileName, bytes.Length);
    }

    public async Task<FilesService.Download> ReadAssignmentFileAsync(Student student, int assignmentId, CancellationToken ct = default)
    {
        var a = await assignments.GetWithCourseAsync(assignmentId, ct);
        if (a?.LmsCourse is null || a.LmsCourse.ClassId != student.ClassId) throw HttpException.NotFound("Assignment not found");
        if (!await access.IsEnrolledAsync(student, a.CourseId, ct)) throw HttpException.NotFound("Assignment not found");
        var row = await assignments.GetSubmissionAsync(assignmentId, student.Id, ct);
        var bytes = row is null ? null : await access.ReadAttachmentAsync(row.AttachmentKey, row.AttachmentData, ct);
        if (bytes is null) throw HttpException.NotFound("No file was submitted");
        return Download(row!.AttachmentMime, row.AttachmentName, bytes);
    }

    // ---------------------------------------------------------------- quizzes

    private static bool Blank(JsonNode? v) =>
        v is null || (v is JsonValue x && (x.GetValueKind() == JsonValueKind.Null || (x.GetValueKind() == JsonValueKind.String && x.GetValue<string>() == "")));

    /// <summary>An answer that is missing, null or '' (a list, even an empty one, counts as given).</summary>
    private static bool Blank(LmsQuizAnswerDto? a) => a is null || (a.Choices is null && a.Flag is null && string.IsNullOrEmpty(a.Text));

    public async Task<LmsQuizTakenDto> TakeQuizAsync(Student student, int quizId, IReadOnlyDictionary<string, LmsQuizAnswerDto?>? answers, CancellationToken ct = default)
    {
        var quiz = await quizzes.LearnerQuizAsync(quizId, student.ClassId, ct) ?? throw HttpException.NotFound("Quiz not found");
        if (!await access.IsEnrolledAsync(student, quiz.CourseId, ct)) throw HttpException.NotFound("Quiz not found");
        if (quiz.DueOn is { } due && due < Clock.Today()) throw HttpException.Conflict("The due date for this test has passed");
        var prior = (await quizzes.AttemptsAsync([student.Id], [quizId], ct)).Count;
        if (prior >= quiz.MaxAttempts) throw HttpException.Conflict("You have used all attempts for this quiz");
        LmsQuizAnswerDto? AnswerTo(string? id) => id is not null && answers is not null && answers.TryGetValue(id, out var a) ? a : null;
        var questions = LmsRules.Questions(quiz.Questions);
        if (questions.Any(q => Blank(AnswerTo(LmsRules.Text(q["id"])))))
            throw HttpException.BadRequest("Answer every question before submitting");

        double score = 0;
        var needsReview = false;
        var safe = new JsonObject();
        foreach (var q in questions)
        {
            var id = LmsRules.Text(q["id"]) ?? "";
            var raw = AnswerTo(id)!;
            var type = LmsRules.Text(q["type"]);
            var choiceCount = (q["choices"] as JsonArray)?.Count ?? 0;
            if (type == "short_answer")
            {
                var answer = (raw.Text ?? "").Trim();
                if (answer.Length == 0 || answer.Length > 2000)
                    throw HttpException.BadRequest("Write an answer of up to 2000 characters for every written question");
                safe[id] = answer;
                needsReview = true;
                continue;
            }
            if (type == "multiple_choice")
            {
                var picked = raw.Choices is { } list ? list.Select(n => n ?? double.NaN).Distinct().Order().ToList() : [];
                if (picked.Count == 0 || picked.Any(i => !LmsRules.IsInteger(i) || i < 0 || i >= choiceCount))
                    throw HttpException.BadRequest("Choose one or more available answers for every question");
                var stored = new JsonArray(picked.Select(i => (JsonNode?)JsonValue.Create((int)i)).ToArray());
                if (LmsRules.SameJson(stored, q["correctIndexes"])) score += LmsRules.Points(q);
                safe[id] = stored;
                continue;
            }
            var value = type == "true_false" && raw.Flag is { } flag
                ? (flag ? 0 : 1)
                : raw.Number ?? double.NaN;
            if (!LmsRules.IsInteger(value) || value < 0 || value >= choiceCount)
                throw HttpException.BadRequest("Choose one available answer for every question");
            safe[id] = (int)value;
            if (value == LmsRules.Number(q["correctIndex"])) score += LmsRules.Points(q);
        }
        var attempt = new LmsQuizAttempt
        {
            QuizId = quizId, StudentId = student.Id, AttemptNo = prior + 1, Answers = safe, Score = (decimal)score,
            MaxScore = (decimal)LmsRules.QuizMaxScore(quiz.Questions), ReviewStatus = needsReview ? "pending_review" : "reviewed",
            CompletedAt = DateTime.UtcNow,
        };
        quizzes.AddAttempt(attempt);
        await unitOfWork.SaveChangesAsync(ct);
        return new LmsQuizTakenDto(attempt.AttemptNo, score, (double)attempt.MaxScore, attempt.ReviewStatus, attempt.CompletedAt);
    }
}
