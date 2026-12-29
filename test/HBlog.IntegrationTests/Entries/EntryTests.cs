using System.Net;
using System.Net.Http.Json;
using System.Text;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Entries;

public class EntryTests
{
    private EntryClient _site = null!;

    [SetUp]
    public async Task SetUp() => _site = await EntryClient.StartAsync();

    [Test]
    public async Task New_entry_is_a_draft_with_its_content_in_order()
    {
        var created = await _site.CreateAsync("서울 여행", "# Day 1", tags: ["Travel", "#travel", "음식", " "], items:
        [
            new(VideoUrl: "https://vimeo.com/76979871", Caption: "first"),
            new(VideoUrl: EntryClient.Video, Caption: "second"),
        ]);

        var entry = (await _site.Http.GetFromJsonAsync<EntryDto>($"{_site.Entries}/{created.Id}"))!;

        Assert.That((entry.Status, entry.PublishedAt, entry.Slug, entry.Body), Is.EqualTo((EntryStatus.Draft, (DateTime?)null, "서울-여행", "# Day 1")));
        Assert.That(entry.Items.Select(i => (i.Video!.Provider, i.Caption)), Is.EqualTo(new[] { ("Vimeo", "first"), ("YouTube", "second") }));
        Assert.That(entry.Tags.Select(t => t.Name), Is.EquivalentTo(new[] { "Travel", "음식" }));
        Assert.That(entry.AuthorName, Is.Not.Null);
        Assert.That(created.AuthorName, Is.EqualTo(entry.AuthorName));
    }

    [Test]
    public async Task Repeated_and_symbol_only_titles_get_their_own_slugs()
    {
        var slugs = new List<string>();
        foreach (var title in new[] { "Hello", "Hello", "Hello", "🎉", "🎉" })
            slugs.Add((await _site.CreateAsync(title)).Slug);

        Assert.That(slugs, Is.EqualTo(new[] { "hello", "hello-2", "hello-3", "post", "post-2" }));
    }

    [Test]
    public async Task Post_and_gallery_can_share_a_slug_but_two_posts_cannot()
    {
        await _site.CreateAsync(slug: "summer");
        await _site.CreateAsync(slug: "summer", type: EntryType.Gallery);

        var duplicate = await _site.PostAsync(new EntryCreateDto { Type = EntryType.Post, Title = "Again", Slug = "summer" });

        Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await _site.ListAsync()).Total, Is.EqualTo(2));
    }

    [Test]
    public async Task Update_replaces_content_but_keeps_the_slug()
    {
        var entry = await _site.CreateAsync("Old", tags: ["A", "B"], items: [new(VideoUrl: EntryClient.Video, Caption: "one"), new(VideoUrl: EntryClient.Video, Caption: "two")]);

        await _site.UpdateAsync(entry.Id, new EntrySaveDto { Title = "New", Body = "new", Tags = ["B", "C"], Items = [new(VideoUrl: EntryClient.Video, Caption: "two")] });
        var updated = (await _site.Http.GetFromJsonAsync<EntryDto>($"{_site.Entries}/{entry.Id}"))!;

        Assert.That((updated.Title, updated.Slug, updated.Body), Is.EqualTo(("New", "old", "new")));
        Assert.That(updated.Tags.Select(t => t.Name), Is.EqualTo(new[] { "B", "C" }));
        Assert.That(updated.Items.Select(i => i.Caption), Is.EqualTo(new[] { "two" }));
    }

    [Test]
    public async Task Republishing_keeps_the_first_publish_date_in_utc()
    {
        var entry = await _site.CreateAsync();
        var first = await _site.PublishAsync(entry.Id);
        var unpublish = await _site.Http.PostAsync($"{_site.Entries}/{entry.Id}/unpublish", null);
        Assert.That((await unpublish.Content.ReadFromJsonAsync<EntryDto>())!.Status, Is.EqualTo(EntryStatus.Draft));

        await _site.PublishAsync(entry.Id);
        var again = (await _site.Http.GetFromJsonAsync<EntryDto>($"{_site.Entries}/{entry.Id}"))!;

        Assert.That(again.Status, Is.EqualTo(EntryStatus.Published));
        Assert.That(again.PublishedAt!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(again.PublishedAt, Is.EqualTo(first.PublishedAt).Within(1).Milliseconds);
        Assert.That(again.PublishedAt, Is.EqualTo(DateTime.UtcNow).Within(1).Minutes);
    }

    [TestCase(EntryType.Post)]
    [TestCase(EntryType.Gallery)]
    public async Task Empty_entries_can_be_drafts_but_not_published(EntryType type)
    {
        var empty = await _site.CreateAsync(body: null, type: type);
        var publishEmpty = await _site.Http.PostAsync($"{_site.Entries}/{empty.Id}/publish", null);
        Assert.That(publishEmpty.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var full = await _site.CreateAsync(body: null, type: type, items: [new(VideoUrl: EntryClient.Video)]);
        await _site.PublishAsync(full.Id);
        var emptied = await _site.Http.PutAsJsonAsync($"{_site.Entries}/{full.Id}", new EntrySaveDto { Title = "Hello" });
        Assert.That(emptied.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task List_filters_and_pages()
    {
        var a = await _site.CreateAsync("100% cotton", tags: ["C#"]);
        var b = await _site.CreateAsync("1000 things");
        var c = await _site.CreateAsync("Photos", type: EntryType.Gallery);
        await _site.PublishAsync(b.Id);

        async Task<IEnumerable<Guid>> Ids(string query) => (await _site.ListAsync(query)).Items.Select(e => e.Id);

        Assert.That(await Ids("?search=100%25"), Is.EqualTo(new[] { a.Id }), "% is not a wildcard");
        Assert.That(await Ids("?search=COTTON"), Is.EqualTo(new[] { a.Id }));
        Assert.That(await Ids("?tag=csharp"), Is.EqualTo(new[] { a.Id }));
        Assert.That(await Ids("?type=Gallery"), Is.EqualTo(new[] { c.Id }));
        Assert.That(await Ids("?status=Published"), Is.EqualTo(new[] { b.Id }));
        Assert.That(await Ids(""), Is.EqualTo(new[] { b.Id, c.Id, a.Id }));
        var page = await _site.ListAsync("?page=2&pageSize=2");
        Assert.That((page.Total, page.Items.Single().Id), Is.EqualTo((3, a.Id)));
        Assert.That((await _site.Http.GetAsync(_site.Entries + "?pageSize=1000")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Deleting_a_tag_keeps_the_entry_and_deleting_an_entry_keeps_the_tag()
    {
        var entry = await _site.CreateAsync(tags: ["A", "B"], items: [new(VideoUrl: EntryClient.Video)]);
        var tags = (await _site.Http.GetFromJsonAsync<List<TagDto>>(_site.Tags))!;

        (await _site.Http.DeleteAsync($"{_site.Tags}/{tags.Single(t => t.Name == "A").Id}")).EnsureSuccessStatusCode();
        var remaining = (await _site.Http.GetFromJsonAsync<EntryDto>($"{_site.Entries}/{entry.Id}"))!;
        Assert.That(remaining.Tags.Select(t => t.Name), Is.EqualTo(new[] { "B" }));

        (await _site.Http.DeleteAsync($"{_site.Entries}/{entry.Id}")).EnsureSuccessStatusCode();
        Assert.That((await _site.Http.GetAsync($"{_site.Entries}/{entry.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _site.Http.GetFromJsonAsync<List<TagDto>>(_site.Tags))!.Select(t => (t.Name, t.EntryCount)), Is.EqualTo(new[] { ("B", 0) }));
    }

    [TestCase("""{"title":"No type"}""")]
    [TestCase("""{"type":"Post"}""")]
    [TestCase("""{"type":"Post","title":"   "}""")]
    [TestCase("""{"type":7,"title":"Bad type"}""")]
    [TestCase("""{"type":"Post","title":"Bad slug","slug":"Not A Slug"}""")]
    [TestCase("""{"type":"Post","title":"Bad video","items":[{"videoUrl":"https://example.com/x.mp4"}]}""")]
    [TestCase("""{"type":"Post","title":"Empty item","items":[{"caption":"?"}]}""")]
    [TestCase("""{"type":"Post","title":"Unknown photo","items":[{"mediaId":"01959b38-b3f9-7ec5-8ac8-e353bfe08a2d"}]}""")]
    [TestCase("""{"type":"Post","title":"Bad tag","tags":["!!!"]}""")]
    public async Task Invalid_entries_are_rejected(string json)
    {
        var response = await _site.Http.PostAsync(_site.Entries, new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _site.ListAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task User_list_is_gone()
        => Assert.That((await _site.Http.GetAsync("/api/users")).StatusCode, Is.AnyOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed));
}
