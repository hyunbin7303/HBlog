using System.Net.Http.Headers;
using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Testcontainers.PostgreSql;

// Every test signs up its own users and sites, so they do not disturb each other.
[assembly: Parallelizable(ParallelScope.Fixtures)]

namespace HBlog.IntegrationTests;

/// <summary>Runs the real API against one throwaway Postgres container for the whole test run.</summary>
[SetUpFixture]
public class ApiFixture
{
    public const string Password = "Testing1234";
    private static readonly PostgreSqlContainer Postgres = new PostgreSqlBuilder("postgres:18").Build();

    private const string StorageImage = "chrislusf/seaweedfs:4.59";
    private static readonly IContainer Storage = new ContainerBuilder(StorageImage)
        .WithCommand("server", "-s3", "-dir=/data")
        .WithPortBinding(8333, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8333).ForPath("/")))
        .Build();

    public static WebApplicationFactory<Program> Api { get; private set; } = null!;
    private static Guid _hostSiteId;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        await Task.WhenAll(Postgres.StartAsync(), Storage.StartAsync());
        var storageUrl = $"http://{Storage.Hostname}:{Storage.GetMappedPublicPort(8333)}";
        Api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", Postgres.GetConnectionString());
            // Every setting, so that real ones saved on a developer's computer are never used.
            builder.UseSetting("Media:ServiceUrl", storageUrl);
            builder.UseSetting("Media:PublicBaseUrl", storageUrl + "/hblog-media");
            builder.UseSetting("Media:Bucket", "hblog-media");
            builder.UseSetting("Media:AccessKey", "test");
            builder.UseSetting("Media:SecretKey", "test");
            builder.UseSetting("Media:CreateBucket", "true");
        });
        Api.CreateClient().Dispose();
        var host = Site.Create("Host", "host", await QueryAsync(db => db.Users.Select(u => u.Id).FirstAsync()));
        await QueryAsync(db => { db.Sites.Add(host); return db.SaveChangesAsync(); });
        _hostSiteId = host.Id;
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (Api is not null) await Api.DisposeAsync();
        await Postgres.DisposeAsync();
        await Storage.DisposeAsync();
    }

    /// <summary>Registers a new account and returns a client signed in as it.</summary>
    public static async Task<TestUser> SignUpAsync()
    {
        var name = "u" + Guid.NewGuid().ToString("N")[..12];
        var email = $"{name}@example.com";
        var client = Api.CreateClient();

        var register = await client.PostAsJsonAsync("/api/account/register", Registration(name, await CreateInviteAsync()));
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/account/login", new LoginDto { UserName = name, Password = Password });
        login.EnsureSuccessStatusCode();
        var account = (await login.Content.ReadFromJsonAsync<AccountDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", account.Token);

        var id = await QueryAsync(db => db.Users.Where(u => u.UserName == name).Select(u => u.Id).SingleAsync());
        return new TestUser(id, name, email, client);
    }

    public static RegisterDto Registration(string name, string? invite) => new()
    {
        UserName = name, Email = $"{name}@example.com", Password = Password, FirstName = "Test", LastName = "User", InviteToken = invite,
    };

    /// <summary>An invite to start a site of one's own, from an owner who is always there.</summary>
    private static async Task<string> CreateInviteAsync()
    {
        var (invite, token) = Invite.Create(_hostSiteId, "Tester", null);
        await QueryAsync(db => { db.Invites.Add(invite); return db.SaveChangesAsync(); });
        return token;
    }

    public static async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

public sealed record TestUser(Guid Id, string Name, string Email, HttpClient Client)
{
    public async Task<SiteDto> CreateSiteAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/sites", new SiteSaveDto("My site", NewSlug()));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SiteDto>())!;
    }

    public async Task AddMemberAsync(SiteDto site, TestUser user, SiteRole role)
        => (await Client.PostAsJsonAsync($"/api/sites/{site.Id}/members", new MemberAddDto(user.Email, role))).EnsureSuccessStatusCode();

    public static string NewSlug() => "site-" + Guid.NewGuid().ToString("N");
}
