using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Registrations;

namespace SchoolERP.Application;

/// <summary>
/// Registers the application layer: the services that hold the business rules. Each module lists its own services in
/// Registrations/&lt;Module&gt;ServiceRegistrations.cs. Called from Program.cs as <c>builder.Services.AddApplication()</c>.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddCoreServices();       // settings, boards, auth, rights, students, messaging, generic CRUD
        services.AddAcademicsServices();  // classes, subjects, calendar, homework, timetable, scheduling, promotion
        services.AddAttendanceServices(); // attendance, monthly register, student leave, leave types
        services.AddExamsServices();      // exams, grading, progress cards
        services.AddHrServices();         // staff, HR, payroll, recruitment, reviews, files
        services.AddFeesServices();       // fees, payments, refunds, adjustments, fee groups, bookkeeping
        services.AddAdmissionsServices(); // enquiries, applications, tests/interviews/offers, enrolment
        services.AddLibraryServices();    // books, loans and fines, reservations, categories, cards
        services.AddTransportServices();  // fleet, routes, riders, fees, boarding attendance, GPS
        services.AddHostelServices();     // hostels, rooms, allocation, fees, roll call, mess menu, visitors
        services.AddPortalServices();     // student logins, parent profiles, the parent/student portal
        services.AddActivitiesServices(); // events, trips, clubs, participants, consent, billing
        services.AddCommunicationServices(); // feedback and grievances
        services.AddDocumentsServices();  // certificates, certificate wording, ID cards
        services.AddLmsServices();        // LMS courses, lessons, materials, assignments, quizzes, the portal side

        return services;
    }
}
