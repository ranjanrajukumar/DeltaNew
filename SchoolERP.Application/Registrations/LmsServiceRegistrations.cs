using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Lms;

namespace SchoolERP.Application.Registrations;

/// <summary>Learning platform: courses, enrollments, modules, lessons and parts, materials, assignments, quizzes, the student portal side.</summary>
internal static class LmsServiceRegistrations
{
    public static IServiceCollection AddLmsServices(this IServiceCollection services)
    {
        services.AddScoped<LmsFileStore>();
        services.AddScoped<LmsAccess>();
        services.AddScoped<ILmsCourseService, LmsCourseService>();
        services.AddScoped<ILmsContentService, LmsContentService>();
        services.AddScoped<ILmsAssignmentService, LmsAssignmentService>();
        services.AddScoped<ILmsQuizService, LmsQuizService>();
        services.AddScoped<ILmsLearnerService, LmsLearnerService>();

        return services;
    }
}
