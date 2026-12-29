using System.Net;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Sites;

public class SiteManagementTests
{
    [Test]
    public async Task Owner_can_update_the_site()
    {
        var owner = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        var slug = TestUser.NewSlug();

        var response = await owner.Client.PutAsJsonAsync($"/api/sites/{site.Id}", new SiteSaveDto("Renamed", slug));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var updated = await owner.Client.GetFromJsonAsync<SiteDto>($"/api/sites/{site.Id}");
        Assert.That((updated!.Name, updated.Slug), Is.EqualTo(("Renamed", slug)));
    }

    [Test]
    public async Task Members_can_be_added_promoted_and_removed()
    {
        var owner = await ApiFixture.SignUpAsync();
        var friend = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        var members = $"/api/sites/{site.Id}/members";

        await owner.AddMemberAsync(site, friend, SiteRole.Editor);
        var promote = await owner.Client.PutAsJsonAsync($"{members}/{friend.Id}", new MemberRoleDto(SiteRole.Owner));
        Assert.That(promote.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var list = await owner.Client.GetFromJsonAsync<List<MemberDto>>(members);
        Assert.That(list!.Select(m => (m.UserId, m.Role)), Is.EqualTo(new[] { (owner.Id, SiteRole.Owner), (friend.Id, SiteRole.Owner) }));

        var remove = await owner.Client.DeleteAsync($"{members}/{friend.Id}");
        Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await friend.Client.GetAsync($"/api/sites/{site.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Last_owner_cannot_leave_or_step_down()
    {
        var owner = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        var self = $"/api/sites/{site.Id}/members/{owner.Id}";

        Assert.That((await owner.Client.DeleteAsync(self)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await owner.Client.PutAsJsonAsync(self, new MemberRoleDto(SiteRole.Editor))).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Slug_already_in_use_is_a_conflict()
    {
        var first = await (await ApiFixture.SignUpAsync()).CreateSiteAsync();
        var other = await ApiFixture.SignUpAsync();
        var otherSite = await other.CreateSiteAsync();

        var create = await other.Client.PostAsJsonAsync("/api/sites", new SiteSaveDto("Copy", first.Slug));
        var update = await other.Client.PutAsJsonAsync($"/api/sites/{otherSite.Id}", new SiteSaveDto("Copy", first.Slug));

        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [TestCase("", "ok-slug")]
    [TestCase("   ", "ok-slug")]
    [TestCase("Name", "Not A Slug")]
    [TestCase("Name", "")]
    [TestCase("Name", "서울")]
    public async Task Invalid_site_details_are_rejected(string name, string slug)
    {
        var owner = await ApiFixture.SignUpAsync();

        var response = await owner.Client.PostAsJsonAsync("/api/sites", new SiteSaveDto(name, slug));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("""{"email":"EMAIL","role":"King"}""", HttpStatusCode.BadRequest)]
    [TestCase("""{"email":"EMAIL","role":99}""", HttpStatusCode.BadRequest)]
    [TestCase("""{"email":"EMAIL"}""", HttpStatusCode.BadRequest)]
    [TestCase("""{"email":"nobody@example.com","role":"Editor"}""", HttpStatusCode.NotFound)]
    public async Task Invalid_members_are_rejected(string json, HttpStatusCode expected)
    {
        var owner = await ApiFixture.SignUpAsync();
        var friend = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();

        var response = await owner.Client.PostAsync($"/api/sites/{site.Id}/members",
            new StringContent(json.Replace("EMAIL", friend.Email), System.Text.Encoding.UTF8, "application/json"));

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task Migration_endpoint_is_gone()
        => Assert.That((await ApiFixture.Api.CreateClient().PostAsync("/migration", null)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

    [TestCase("/swagger/v1/swagger.json")]
    [TestCase("/openapi/v1.json")]
    public async Task Api_description_includes_sites(string url)
        => Assert.That(await ApiFixture.Api.CreateClient().GetStringAsync(url), Does.Contain("/api/sites/{siteId}"));
}
