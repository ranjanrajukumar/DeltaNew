using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SchoolERP.Application.Common.Interfaces;

namespace SchoolERP.API.Filters;

/// <summary>
/// The Node app's gate in front of /api/transport: a teacher reaches transport only to take bus attendance (with the routes and
/// stops it lists); everything else is for the office and the accountant.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class TransportAccessAttribute : Attribute, IActionFilter
{
    private static readonly string[] TeacherPaths = ["/api/transport/attendance", "/api/transport/routes", "/api/transport/stops"];

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var user = context.HttpContext.RequestServices.GetRequiredService<ICurrentUser>();
        var path = context.HttpContext.Request.Path.Value?.TrimEnd('/') ?? "";
        if (user.Role == "teacher" && !TeacherPaths.Any(p => path.Equals(p, StringComparison.OrdinalIgnoreCase) || path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase)))
            context.Result = new ObjectResult(new { error = "Forbidden" }) { StatusCode = 403 };
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
