#nullable enable
using System.Security.Claims;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Data;
using HBlog.Infrastructure.Extensions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HBlog.Infrastructure.Authentications;

/// <summary>
/// Tokens are valid for a week. This makes them stop at once when the password changes or
/// the account is deleted.
/// </summary>
public static class SessionCheck
{
    private const string ClaimType = "session";

    public static Claim ClaimFor(User user) => new(ClaimType, Of(user.SecurityStamp));

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var id = principal.GetUserId();
        var current = await context.HttpContext.RequestServices.GetRequiredService<AppDbContext>().Users
            .Where(u => u.Id == id && !u.IsDeleted).Select(u => new { u.SecurityStamp }).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        if (current is null || principal.FindFirstValue(ClaimType) != Of(current.SecurityStamp))
            context.Fail("This sign-in has ended.");
    }

    private static string Of(string? stamp) => Invite.Hash(stamp ?? string.Empty)[..16];
}
