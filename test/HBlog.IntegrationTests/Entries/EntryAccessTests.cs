using System.Net;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.IntegrationTests.Media;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Entries;

/// <summary>Proves that content on one site cannot be reached through another.</summary>
public class EntryAccessTests
{
    // {0} = site id, {1} = entry id, {2} = tag id, {3} = photo id
    private static readonly object[] ItemRoutes =
    [
        new object[] { "GET", "/api/sites/{0}/entries/{1}" },
        new object[] { "PUT", "/api/sites/{0}/entries/{1}" },
        new object[] { "DELETE", "/api/sites/{0}/entries/{1}" },
        new object[] { "POST", "/api/sites/{0}/entries/{1}/publish" },
        new object[] { "POST", "/api/sites/{0}/entries/{1}/unpublish" },
        new object[] { "DELETE", "/api/sites/{0}/tags/{2}" },
        new object[] { "PUT", "/api/sites/{0}/media/{3}" },
        new object[] { "DELETE", "/api/sites/{0}/media/{3}" },
    ];

    private static readonly object[] SiteRoutes =
    [
        new object[] { "GET", "/api/sites/{0}/entries" },
        new object[] { "POST", "/api/sites/{0}/entries" },
        new object[] { "GET", "/api/sites/{0}/tags" },
        new object[] { "GET", "/api/sites/{0}/media" },
        new object[] { "POST", "/api/sites/{0}/media" },
    ];

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string method, string route, Guid siteId, Guid entryId, Guid tagId, Guid mediaId)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), string.Format(route, siteId, entryId, tagId, mediaId));
        if (route.EndsWith("/media") && method == "POST")
            request.Content = new MultipartFormDataContent { { new ByteArrayContent(Photos.Jpeg(8, 8)), "File", "x.jpg" } };
        else if (route.Contains("/media/") && method == "PUT")
            request.Content = JsonContent.Create(new MediaUpdateDto("Hijacked"));
        else if (method == "PUT" || route.EndsWith("/entries") && method == "POST")
            request.Content = JsonContent.Create(new EntryCreateDto { Type = EntryType.Post, Title = "Hijacked", Body = "x" });
        return (await client.SendAsync(request)).StatusCode;
    }

    private static async Task<(EntryClient Owner, EntryDto Entry, TagDto Tag, MediaDto Photo, Func<Task<string>> Snapshot)> VictimAsync()
    {
        var owner = await EntryClient.StartAsync();
        var entry = await owner.PublishAsync((await owner.CreateAsync(tags: ["Travel"])).Id);
        var tag = (await owner.Http.GetFromJsonAsync<List<TagDto>>(owner.Tags))!.Single();
        var photo = await owner.UploadAsync("mine");
        return (owner, entry, tag, photo, async () =>
            await owner.Http.GetStringAsync(owner.Entries) + await owner.Http.GetStringAsync($"{owner.Entries}/{entry.Id}") + await owner.Http.GetStringAsync(owner.Tags) + await owner.Http.GetStringAsync(owner.Media));
    }

    [TestCaseSource(nameof(ItemRoutes))]
    [TestCaseSource(nameof(SiteRoutes))]
    public async Task Outsider_gets_404_and_changes_nothing(string method, string route)
    {
        var (owner, entry, tag, photo, snapshot) = await VictimAsync();
        var intruder = await EntryClient.StartAsync();
        var before = await snapshot();

        Assert.That(await SendAsync(intruder.Http, method, route, owner.Site.Id, entry.Id, tag.Id, photo.Id), Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await snapshot(), Is.EqualTo(before));
    }

    /// <summary>The role check passes here, so only the site filter on the lookup protects the content.</summary>
    [TestCaseSource(nameof(ItemRoutes))]
    public async Task Ids_from_another_site_are_not_found_through_my_own(string method, string route)
    {
        var (_, entry, tag, photo, snapshot) = await VictimAsync();
        var intruder = await EntryClient.StartAsync();
        var before = await snapshot();

        Assert.That(await SendAsync(intruder.Http, method, route, intruder.Site.Id, entry.Id, tag.Id, photo.Id), Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await snapshot(), Is.EqualTo(before));
    }

    [TestCaseSource(nameof(ItemRoutes))]
    [TestCaseSource(nameof(SiteRoutes))]
    public async Task Editor_can_use_every_content_route(string method, string route)
    {
        var (owner, entry, tag, photo, _) = await VictimAsync();
        var editor = await ApiFixture.SignUpAsync();
        await owner.User.AddMemberAsync(owner.Site, editor, SiteRole.Editor);

        Assert.That((int)await SendAsync(editor.Client, method, route, owner.Site.Id, entry.Id, tag.Id, photo.Id), Is.InRange(200, 204));
    }

    [Test]
    public async Task Photo_from_another_site_cannot_be_used()
    {
        var photo = await (await EntryClient.StartAsync()).UploadAsync();
        var intruder = await EntryClient.StartAsync();

        var response = await intruder.PostAsync(new EntryCreateDto { Type = EntryType.Gallery, Title = "Stolen", Items = [new(photo.Id)] });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Lists_and_tags_are_separate_per_site()
    {
        var mine = await EntryClient.StartAsync();
        var other = await EntryClient.StartAsync();
        await other.CreateAsync("Same title", tags: ["Travel"]);

        var entry = await mine.CreateAsync("Same title", tags: ["travel"]);

        Assert.That(entry.Slug, Is.EqualTo("same-title"));
        Assert.That(entry.Tags.Single().Name, Is.EqualTo("travel"));
        Assert.That((await mine.ListAsync()).Items.Select(e => e.Id), Is.EqualTo(new[] { entry.Id }));
        Assert.That((await mine.Http.GetFromJsonAsync<List<TagDto>>(mine.Tags))!.Single().EntryCount, Is.EqualTo(1));
    }
}
