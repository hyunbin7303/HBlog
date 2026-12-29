using System.Text.Json;
using System.Text.Json.Serialization;
#nullable enable
using HBlog.Api.Extensions;
using HBlog.Infrastructure.Data;
using HBlog.Infrastructure.Extensions;
using HBlog.Infrastructure.Middlewares;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using System.Diagnostics;
using System.Text.RegularExpressions;
using HBlog.Api.Middlewares;

public class Program
{
    private static string? _token = string.Empty;
    private static string? _connStr = string.Empty;
    private static IConfiguration _config;
    private static void SetCredentials(string env)
    {
        if (env == "dev" || env == "Development" || string.IsNullOrEmpty(env))
        {
            _token = _config["TokenKey"];
            _connStr = _config.GetConnectionString("DefaultConnection");
        }
        else
        {
            _token = Environment.GetEnvironmentVariable("TOKEN_KEY");
            var m = Regex.Match(Environment.GetEnvironmentVariable("DATABASE_URL")!, @"postgres://(.*):(.*)@(.*):(.*)/(.*)");
            _connStr =
                $"Server={m.Groups[3]};Port={m.Groups[4]};User Id={m.Groups[1]};Password={m.Groups[2]};Database={m.Groups[5]};sslmode=Prefer;Trust Server Certificate=true";
        }
    }

    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        _config = builder.Configuration;
        Console.WriteLine("Env:" + Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
        SetCredentials(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")!);
        var isProd = builder.Environment.IsProduction();

        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        // Numbers are only numbers, never strings. This also keeps the OpenAPI description precise.
        builder.Services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        builder.Services.AddEndpointsApiExplorer();


		builder.Services.AddProblemDetails(options =>
        {
            
            options.CustomizeProblemDetails = (context) =>
            {
                context.ProblemDetails.Instance =
                    $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
                context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);
                Activity? activity = context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity;
                context.ProblemDetails.Extensions.TryAdd("traceId", activity?.Id);
            };
        });
        builder.Services.AddOpenApi(o => o.AddDocumentTransformer((document, _, _) =>
        {
            // An optional field adds null to the values of its enum, for every other field too.
            // The optional field says so itself, so the enum does not have to.
            foreach (var schema in document.Components?.Schemas?.Values ?? [])
            {
                for (var i = (schema.Enum?.Count ?? 0) - 1; i >= 0; i--)
                {
                    if (schema.Enum![i] is null || schema.Enum[i].GetValueKind() == JsonValueKind.Null) schema.Enum.RemoveAt(i);
                }
            }
            return Task.CompletedTask;
        }));
        builder.Services.AddPublicApi(builder.Configuration);

        builder.Services.AddDbContext<AppDbContext>((_, opt) =>
        {
            opt.UseNpgsql(_connStr, config =>
            {
                config.CommandTimeout(30);
                config.MigrationsHistoryTable("__EFMigrationHistory");
                config.MigrationsAssembly(typeof(AppDbContext).Assembly);
            });
        });

        
        builder.Services.AddApplicationServices(builder.Configuration);
        builder.Services.AddIdentityServices(_token, builder.Configuration);
        builder.Services.AddSwaggerDocumentation();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        var app = builder.Build();
        if (isProd)
        {
            // Heroku's router adds the visitor's address as the last one in the header.
            var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
            forwarded.KnownIPNetworks.Clear();
            forwarded.KnownProxies.Clear();
            app.UseForwardedHeaders(forwarded);
        }
        app.UseExceptionHandler();
        app.UseSwagger();
        app.UseSwaggerUI();

        // Add Scalar for OpenApi
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.AddDocument(PublicApiExtensions.Name, "Public API").AddDocument("v1", "Admin API");
            options.EnabledClients = [ScalarClient.Curl, ScalarClient.HttpClient, ScalarClient.Axios, ScalarClient.Fetch, ScalarClient.Wget, ScalarClient.WebRequest, ScalarClient.RestMethod];
            options.EnabledTargets = [ScalarTarget.Node, ScalarTarget.CSharp, ScalarTarget.Shell, ScalarTarget.PowerShell];
        });

        // Only the public API opts in. The admin screen is served from this same address.
        app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<CorrelationMiddleware>();
		app.MapControllers();
        app.UseAdminScreen();

        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;

        await Seed.SeedDataAsync(services, isProd);
        await app.RunAsync();
    }
}
