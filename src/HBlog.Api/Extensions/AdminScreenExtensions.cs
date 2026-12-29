using Microsoft.AspNetCore.StaticFiles;

namespace HBlog.Api.Extensions;

internal static class AdminScreenExtensions
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' https: http: data: blob:; style-src 'self' 'unsafe-inline'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    /// <summary>Serves the built admin screen from wwwroot/admin. The Docker image puts it there.</summary>
    internal static void UseAdminScreen(this WebApplication app)
    {
        var options = new StaticFileOptions { OnPrepareResponse = SetHeaders };
        app.UseStaticFiles(options);
        app.MapGet("/", () => Results.Redirect("/admin")).ExcludeFromDescription();
        // Every page of the admin screen has its own address, handled in the browser.
        app.MapFallbackToFile("/admin/{*path:nonfile}", "admin/index.html", options);
    }

    private static void SetHeaders(StaticFileResponseContext context)
    {
        var headers = context.Context.Response.Headers;
        if (context.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "no-cache";
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        }
        else
        {
            // File names change whenever their contents do.
            headers.CacheControl = "public, max-age=31536000, immutable";
        }
        headers.XContentTypeOptions = "nosniff";
    }
}
