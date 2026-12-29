using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using HBlog.Api.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace HBlog.Api.Extensions;

internal static class PublicApiExtensions
{
    /// <summary>Names the public API's OpenAPI document, CORS policy and rate limit.</summary>
    public const string Name = "public";

    internal static void AddPublicApi(this IServiceCollection services, IConfiguration config)
    {
        // Browsers ask for permission without sending the key, so every website may ask.
        // RequireSiteKey then checks the website, with an answer its page can read.
        services.AddCors(o => o.AddPolicy(Name, p => p.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader().SetPreflightMaxAge(TimeSpan.FromHours(2))));

        var perMinute = config.GetValue("PublicApi:RequestsPerMinute", 600);
        services.AddRateLimiter(o =>
        {
            o.AddPolicy(Name, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) }));
            o.OnRejected = async (context, ct) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                    response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                await response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = $"Up to {perMinute} requests a minute are allowed. Check that the page does not fetch in a loop.",
                }, options: null, contentType: "application/problem+json", ct);
            };
        });

        services.AddOpenApi(Name, o =>
        {
            o.ShouldInclude = d => d.GroupName == Name;
            // Matches the names in the answers. The API itself accepts either case.
            o.AddOperationTransformer((operation, _, _) =>
            {
                foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
                    parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(parameter.Name!);
                return Task.CompletedTask;
            });
            o.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Site content API",
                    Version = "v1",
                    Description = $"Read-only access to one site's published posts and galleries. Send the site's key in the {RequireSiteKeyAttribute.Header} header with every request. " +
                                  "Dates are UTC in ISO 8601. Errors are JSON objects whose \"detail\" says what went wrong. Answers may be cached for a minute.",
                };
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["SiteKey"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = RequireSiteKeyAttribute.Header,
                };
                document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("SiteKey", document)] = [] }];
                return Task.CompletedTask;
            });
        });
    }
}
