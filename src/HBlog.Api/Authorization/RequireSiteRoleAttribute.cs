using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HBlog.Api.Authorization;

/// <summary>
/// Allows the request only when the signed-in user holds at least this role on the site
/// named by the <c>{siteId}</c> route value. Every route containing <c>{siteId}</c> needs it.
/// Non-members get 404, so they cannot find out which sites exist.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireSiteRoleAttribute(SiteRole minimum) : Attribute, IAsyncAuthorizationFilter
{
    public const string RouteKey = "siteId";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        SiteRole? role = null;
        if (Guid.TryParse(context.RouteData.Values[RouteKey]?.ToString(), out var siteId))
        {
            role = await http.RequestServices.GetRequiredService<ISiteRepository>()
                .GetRoleAsync(siteId, http.User.GetUserId(), http.RequestAborted);
        }

        if (role is null)
            context.Result = new NotFoundResult();
        else if (role < minimum)
            context.Result = new ForbidResult();
    }
}
