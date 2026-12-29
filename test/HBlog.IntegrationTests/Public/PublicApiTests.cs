using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HBlog.Api.Controllers.Public;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.IntegrationTests.Entries;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Public;

/// <summary>What a website built by someone else sees.</summary>
public class PublicApiTests
{
    private static HttpClient Website(string? key, string? origin = null, HttpClient? client = null)
    {
        client ??= ApiFixture.Api.CreateClient();
        if (key is not null) client.DefaultRequestHeaders.Add("X-Api-Key", key);
        if (origin is not null) client.DefaultRequestHeaders.Add("Origin", origin);
        return client;
    }

    private static async Task<ApiKeyDto> CreateKeyAsync(EntryClient owner, string name = "My website")
    {
        var response = await owner.Http.PostAsJsonAsync($"/api/sites/{owner.Site.Id}/keys", new ApiKeyCreateDto(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApiKeyDto>())!;
    }

    private static async Task<(EntryClient Owner, HttpClient Web, ApiKeyDto Key)> StartAsync()
    {
        var owner = await EntryClient.StartAsync();
        var key = await CreateKeyAsync(owner);
        return (owner, Website(key.Value), key);
    }

    private static Task<HttpResponseMessage> AllowAsync(EntryClient owner, params string[] origins)
        => owner.Http.PutAsJsonAsync($"/api/sites/{owner.Site.Id}/allowed-origins", new AllowedOriginsDto([.. origins]));

    private static Task<PagedDto<PublicEntrySummaryDto>?> ListAsync(HttpClient web, string path)
        => web.GetFromJsonAsync<PagedDto<PublicEntrySummaryDto>>(path);

    [Test]
    public async Task A_website_reads_a_published_post()
    {
        var (owner, web, _) = await StartAsync();
        var photo = await owner.UploadAsync("A dog");
        var post = await owner.CreateAsync("첫 번째 글", "Hello **world**<script>alert(1)</script>", tags: ["Travel"],
            items: [new(VideoUrl: EntryClient.Video, Caption: "Us"), new(MediaId: photo.Id)]);
        await owner.PublishAsync(post.Id);

        var site = await web.GetFromJsonAsync<PublicSiteDto>("/v1/site");
        var list = await ListAsync(web, "/v1/posts");
        var response = await web.GetAsync($"/v1/posts/{Uri.EscapeDataString(post.Slug)}");
        var full = (await response.Content.ReadFromJsonAsync<PublicEntryDto>())!;
        var tags = await web.GetFromJsonAsync<List<PublicTagDto>>("/v1/tags");

        Assert.Multiple(() =>
        {
            Assert.That(site!.Slug, Is.EqualTo(owner.Site.Slug));
            Assert.That(list!.Items.Single().Slug, Is.EqualTo(post.Slug));
            Assert.That(list.Items.Single().Cover!.Url, Is.EqualTo(photo.Url));
            Assert.That(full.Html, Does.StartWith("<p>Hello <strong>world</strong>").And.Not.Contain("script"));
            Assert.That(full.Items.Select(i => i.Kind), Is.EqualTo(new[] { PublicItemKind.Video, PublicItemKind.Photo }));
            Assert.That(full.Items[0].Caption, Is.EqualTo("Us"));
            Assert.That(full.Cover!.Alt, Is.EqualTo("A dog"));
            Assert.That(tags!.Single(), Is.EqualTo(new PublicTagDto("Travel", "travel", 1, 0)));
            Assert.That(response.Headers.CacheControl!.ToString(), Is.EqualTo("public, max-age=60"));
        });
    }

    [Test]
    public async Task Drafts_and_unpublished_entries_are_invisible()
    {
        var (owner, web, _) = await StartAsync();
        var draft = await owner.CreateAsync("Draft", tags: ["Secret"]);
        var withdrawn = await owner.PublishAsync((await owner.CreateAsync("Withdrawn", tags: ["Secret"])).Id);
        (await owner.Http.PostAsync($"{owner.Entries}/{withdrawn.Id}/unpublish", null)).EnsureSuccessStatusCode();

        Assert.That((await ListAsync(web, "/v1/posts"))!.Total, Is.Zero);
        Assert.That((await ListAsync(web, "/v1/posts?tag=secret"))!.Total, Is.Zero);
        Assert.That((await ListAsync(web, "/v1/posts?search=Draft"))!.Total, Is.Zero);
        Assert.That(await web.GetFromJsonAsync<List<PublicTagDto>>("/v1/tags"), Is.Empty);
        foreach (var slug in new[] { draft.Slug, withdrawn.Slug })
            Assert.That((await web.GetAsync($"/v1/posts/{slug}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task A_key_reads_only_its_own_site()
    {
        var (owner, _, _) = await StartAsync();
        var post = await owner.PublishAsync((await owner.CreateAsync("Mine", tags: ["Mine"])).Id);
        var (_, stranger, _) = await StartAsync();

        Assert.That((await ListAsync(stranger, "/v1/posts"))!.Total, Is.Zero);
        Assert.That(await stranger.GetFromJsonAsync<List<PublicTagDto>>("/v1/tags"), Is.Empty);
        Assert.That((await stranger.GetAsync($"/v1/posts/{post.Slug}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Posts_and_galleries_stay_apart_and_can_be_filtered()
    {
        var (owner, web, _) = await StartAsync();
        foreach (var title in new[] { "One", "Two" })
            await owner.PublishAsync((await owner.CreateAsync(title, tags: [title])).Id);
        await owner.PublishAsync((await owner.CreateAsync("Trip", type: EntryType.Gallery, items: [new(VideoUrl: EntryClient.Video)])).Id);

        Assert.That((await ListAsync(web, "/v1/posts"))!.Items.Select(i => i.Title), Is.EqualTo(new[] { "Two", "One" }));
        Assert.That((await ListAsync(web, "/v1/posts?tag=one"))!.Items.Single().Title, Is.EqualTo("One"));
        Assert.That((await ListAsync(web, "/v1/posts?tag=Not a slug"))!.Total, Is.Zero);
        Assert.That((await ListAsync(web, "/v1/posts?page=2&pageSize=1"))!.Items.Single().Title, Is.EqualTo("One"));
        Assert.That((await ListAsync(web, "/v1/galleries"))!.Items.Single().Title, Is.EqualTo("Trip"));
        Assert.That((await web.GetAsync("/v1/galleries/trip")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await web.GetAsync("/v1/posts/trip")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await web.GetAsync("/v1/posts?pageSize=1000")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Bad_and_deleted_keys_are_refused_with_a_reason()
    {
        var (owner, web, key) = await StartAsync();
        var stranger = await EntryClient.StartAsync();
        var path = $"keys/{key.Id}";

        Assert.That((await stranger.Http.DeleteAsync($"/api/sites/{stranger.Site.Id}/{path}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await web.GetAsync("/v1/site")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        (await owner.Http.DeleteAsync($"/api/sites/{owner.Site.Id}/{path}")).EnsureSuccessStatusCode();
        foreach (var client in new[] { web, Website(null), Website("hb_wrong") })
        {
            var response = await client.GetAsync("/v1/posts");
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail, Does.Contain("Website page"));
        }
    }

    [Test]
    public async Task Listed_websites_are_the_only_ones_a_browser_may_use()
    {
        var (owner, server, key) = await StartAsync();
        Assert.That((await Website(key.Value, "https://anything.example").GetAsync("/v1/site")).StatusCode, Is.EqualTo(HttpStatusCode.OK), "no list yet");
        (await AllowAsync(owner, "Example.com/blog", "https://example.com")).EnsureSuccessStatusCode();

        async Task<HttpStatusCode> From(string origin) => (await Website(key.Value, origin).GetAsync("/v1/site")).StatusCode;
        Assert.That(await From("https://example.com"), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await From("http://localhost:5173"), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await From("http://example.com"), Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await From("https://example.com.evil.example"), Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await From("null"), Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await server.GetAsync("/v1/site")).StatusCode, Is.EqualTo(HttpStatusCode.OK), "servers send no origin");

        var connection = await owner.Http.GetFromJsonAsync<ConnectionDto>($"/api/sites/{owner.Site.Id}/connection");
        Assert.That(connection!.AllowedOrigins, Is.EqualTo(new[] { "https://example.com" }));
        Assert.That(connection.Keys.Single().LastUsedAt, Is.Not.Null);
        Assert.That((await AllowAsync(owner, "nonsense")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Testing_a_key_in_the_admin_screen_does_not_count_as_use()
    {
        var (owner, web, key) = await StartAsync();
        async Task<DateTime?> LastUsed() => (await owner.Http.GetFromJsonAsync<ConnectionDto>($"/api/sites/{owner.Site.Id}/connection"))!.Keys.Single().LastUsedAt;

        var test = Website(key.Value);
        test.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");
        (await test.GetAsync("/v1/site")).EnsureSuccessStatusCode();
        Assert.That(await LastUsed(), Is.Null);

        (await web.GetAsync("/v1/site")).EnsureSuccessStatusCode();
        Assert.That(await LastUsed(), Is.Not.Null);
    }

    [Test]
    public async Task Browsers_may_read_answers_and_refusals_but_not_the_admin_api()
    {
        var (_, _, key) = await StartAsync();
        const string origin = "https://example.com";
        static string? Allowed(HttpResponseMessage r) => r.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? v.Single() : null;
        static HttpRequestMessage Preflight(string path)
        {
            var request = new HttpRequestMessage(HttpMethod.Options, path);
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "GET");
            request.Headers.Add("Access-Control-Request-Headers", "x-api-key");
            return request;
        }

        var http = ApiFixture.Api.CreateClient();
        var preflight = await http.SendAsync(Preflight("/v1/posts"));
        Assert.That(preflight.IsSuccessStatusCode && Allowed(preflight) == "*", Is.True);
        Assert.That(Allowed(await Website(key.Value, origin).GetAsync("/v1/site")), Is.EqualTo("*"));
        Assert.That(Allowed(await Website("hb_wrong", origin).GetAsync("/v1/site")), Is.EqualTo("*"));
        Assert.That(Allowed(await http.SendAsync(Preflight("/api/sites"))), Is.Null);
    }

    [Test]
    public async Task Too_many_requests_are_refused_with_a_reason()
    {
        await using var strict = ApiFixture.Api.WithWebHostBuilder(b => b.UseSetting("PublicApi:RequestsPerMinute", "2"));
        var web = Website("hb_wrong", "https://example.com", strict.CreateClient());
        await web.GetAsync("/v1/site");
        await web.GetAsync("/v1/site");
        var response = await web.GetAsync("/v1/site");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(response.Headers.RetryAfter, Is.Not.Null);
        Assert.That(response.Headers.Contains("Access-Control-Allow-Origin"), Is.True);
        Assert.That((await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail, Does.Contain("loop"));
    }

    [Test]
    public async Task Editors_can_see_keys_but_only_owners_change_them()
    {
        var (owner, _, key) = await StartAsync();
        var editor = await ApiFixture.SignUpAsync();
        await owner.User.AddMemberAsync(owner.Site, editor, SiteRole.Editor);
        var site = $"/api/sites/{owner.Site.Id}";

        Assert.That((await editor.Client.GetFromJsonAsync<ConnectionDto>($"{site}/connection"))!.Keys.Single().Value, Is.EqualTo(key.Value));
        Assert.That((await editor.Client.PostAsJsonAsync($"{site}/keys", new ApiKeyCreateDto("x"))).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await editor.Client.DeleteAsync($"{site}/keys/{key.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await editor.Client.PutAsJsonAsync($"{site}/allowed-origins", new AllowedOriginsDto([]))).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task The_description_covers_the_public_api_and_nothing_else()
    {
        var http = ApiFixture.Api.CreateClient();
        var json = await http.GetFromJsonAsync<JsonElement>("/openapi/public.json");
        var paths = json.GetProperty("paths").EnumerateObject().ToList();

        Assert.That(paths.Select(p => p.Name), Is.EquivalentTo(new[]
            { "/v1/site", "/v1/posts", "/v1/posts/{slug}", "/v1/galleries", "/v1/galleries/{slug}", "/v1/tags" }));
        Assert.That(paths.SelectMany(p => p.Value.EnumerateObject()).Select(o => o.Name), Is.All.EqualTo("get"));
        Assert.That(json.GetProperty("paths").GetProperty("/v1/posts").GetProperty("get").GetProperty("parameters").EnumerateArray().Select(p => p.GetProperty("name").GetString()),
            Is.EquivalentTo(new[] { "tag", "search", "page", "pageSize" }));
        Assert.That(json.GetProperty("components").GetProperty("securitySchemes").GetProperty("SiteKey").GetProperty("name").GetString(), Is.EqualTo("X-Api-Key"));
        Assert.That(await http.GetStringAsync("/openapi/v1.json"), Does.Not.Contain("/v1/posts"));
        Assert.That(typeof(PublicController).IsDefined(typeof(Api.Authorization.RequireSiteKeyAttribute), false), Is.True);
    }
}
