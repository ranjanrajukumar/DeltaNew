using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>LMS courses, modules, lessons and parts, materials, assignments and submissions, quizzes and attempts.</summary>
internal static class LmsRepositoryRegistrations
{
    public static IServiceCollection AddLmsRepositories(this IServiceCollection services)
    {
        services.AddScoped<ILmsCourseRepository, LmsCourseRepository>();
        services.AddScoped<ILmsModuleRepository, LmsModuleRepository>();
        services.AddScoped<ILmsLessonRepository, LmsLessonRepository>();
        services.AddScoped<ILmsMaterialRepository, LmsMaterialRepository>();
        services.AddScoped<ILmsAssignmentRepository, LmsAssignmentRepository>();
        services.AddScoped<ILmsQuizRepository, LmsQuizRepository>();

        return services;
    }
}
