using HBlog.Domain.Repositories;
using HBlog.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HBlog.Api.Authorization;

/// <summary>
/// Finds the site from the key in the request. Refusals say what to change, because whoever
/// is building the website, or their AI tool, sees only this answer.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequireSiteKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string Header = "X-Api-Key";
    private static readonly object SiteIdItem = new();

    public static Guid GetSiteId(HttpContext http) => (Guid)http.Items[SiteIdItem]!;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        http.Response.Headers.Append("Vary", $"{Header}, Origin");

        var key = http.Request.Headers[Header].ToString().Trim();
        if (key.Length == 0)
        {
            context.Result = Refuse(StatusCodes.Status401Unauthorized, $"Send the site's key in the {Header} header. Keys are on the Website page of the admin screen.");
            return;
        }

        // The admin screen tests keys too. That must not look like a website using them.
        var fromAdminScreen = http.Request.Headers["Sec-Fetch-Site"] == "same-origin";
        var access = await http.RequestServices.GetRequiredService<IApiKeyRepository>().UseAsync(key, !fromAdminScreen, http.RequestAborted);
        if (access is null)
        {
            context.Result = Refuse(StatusCodes.Status401Unauthorized, "This key does not exist or was deleted. Copy a current one from the Website page of the admin screen.");
            return;
        }

        // Only browsers send an origin. Servers and build tools are recognised by their key alone.
        var origin = http.Request.Headers.Origin.ToString();
        if (origin.Length > 0 && access.AllowedOrigins.Count > 0
            && !access.AllowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) && !WebOrigin.IsLocal(origin))
        {
            context.Result = Refuse(StatusCodes.Status403Forbidden, $"{origin} is not on this site's list of allowed websites. Add it on the Website page of the admin screen.");
            return;
        }

        http.Items[SiteIdItem] = access.SiteId;
    }

    private static ObjectResult Refuse(int status, string detail)
        => new(new ProblemDetails { Status = status, Title = status == StatusCodes.Status401Unauthorized ? "Unauthorized" : "Forbidden", Detail = detail }) { StatusCode = status };
}
