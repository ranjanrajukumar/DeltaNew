namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>A student's lesson progress, assignment scores and quiz results.</summary>
public sealed record LmsGradebookRowDto(
    int StudentId, string AdmissionNo, string Name, int LessonsViewed, int LessonViews, int LessonsCompleted, int LessonsTotal, string CourseStatus,
    List<LmsGradebookCellDto> Assignments, List<LmsGradebookQuizCellDto> Quizzes);
