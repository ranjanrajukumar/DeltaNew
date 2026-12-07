using Microsoft.AspNetCore.Mvc.Filters;
using SchoolERP.Application.Interfaces.Services;

namespace SchoolERP.API.Filters;

/// <summary>
/// Runs before every portal action (portal.routes.js router.use): resolves the signed-in parent's children or the student's own
/// record, and keeps a student's portal read-only apart from the requests they may make themselves.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PortalAccessAttribute : Attribute, IAsyncActionFilter
{
    private const string Prefix = "/api/portal";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var path = http.Request.Path.Value ?? "";
        var relative = path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? path[Prefix.Length..] : path;
        await http.RequestServices.GetRequiredService<IPortalService>()
            .AuthorizeAsync(http.Request.Method, relative.TrimEnd('/'), http.RequestAborted);
        await next();
    }
}
