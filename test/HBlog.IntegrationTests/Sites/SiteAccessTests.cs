using System.Net;
using System.Net.Http.Json;
using HBlog.Api.Authorization;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Data;
using HBlog.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Sites;

/// <summary>Proves that people can only reach their own sites, and only do what their role allows.</summary>
public class SiteAccessTests
{
    // {0} = site id, {1} = id of an existing member of that site
    private static readonly object[] ReadRoutes =
    [
        new object[] { "GET", "/api/sites/{0}" },
        new object[] { "GET", "/api/sites/{0}/members" },
    ];

    private static readonly object[] OwnerRoutes =
    [
        new object[] { "PUT", "/api/sites/{0}" },
        new object[] { "POST", "/api/sites/{0}/members" },
        new object[] { "PUT", "/api/sites/{0}/members/{1}" },
        new object[] { "DELETE", "/api/sites/{0}/members/{1}" },
    ];

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string route, SiteDto site, Guid memberId, string email)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), string.Format(route, site.Id, memberId));
        if (method is "PUT" or "POST")
        {
            object body = route.Contains("{1}") ? new MemberRoleDto(SiteRole.Owner)
                : route.EndsWith("members") ? new MemberAddDto(email, SiteRole.Owner)
                : new SiteSaveDto("Hijacked", TestUser.NewSlug());
            request.Content = JsonContent.Create(body, body.GetType());
        }
        return client.SendAsync(request);
    }

    private static async Task<string> SnapshotAsync(Guid siteId)
    {
        var site = await ApiFixture.QueryAsync(db => db.Sites.AsNoTracking().Include(s => s.Memberships).SingleAsync(s => s.Id == siteId));
        return $"{site.Name}|{site.Slug}|" + string.Join(",", site.Memberships.OrderBy(m => m.UserId).Select(m => $"{m.UserId}:{m.Role}"));
    }

    [TestCaseSource(nameof(ReadRoutes))]
    [TestCaseSource(nameof(OwnerRoutes))]
    public async Task Owner_of_another_site_gets_404_and_changes_nothing(string method, string route)
    {
        var victim = await ApiFixture.SignUpAsync();
        var editor = await ApiFixture.SignUpAsync();
        var site = await victim.CreateSiteAsync();
        await victim.AddMemberAsync(site, editor, SiteRole.Editor);
        var intruder = await ApiFixture.SignUpAsync();
        await intruder.CreateSiteAsync();
        var before = await SnapshotAsync(site.Id);

        var response = await SendAsync(intruder.Client, method, route, site, editor.Id, intruder.Email);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await SnapshotAsync(site.Id), Is.EqualTo(before));
    }

    [TestCaseSource(nameof(OwnerRoutes))]
    public async Task Editor_cannot_manage_the_site(string method, string route)
    {
        var owner = await ApiFixture.SignUpAsync();
        var editor = await ApiFixture.SignUpAsync();
        var other = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        await owner.AddMemberAsync(site, editor, SiteRole.Editor);
        var before = await SnapshotAsync(site.Id);

        var response = await SendAsync(editor.Client, method, route, site, editor.Id, other.Email);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await SnapshotAsync(site.Id), Is.EqualTo(before));
    }

    [TestCaseSource(nameof(ReadRoutes))]
    public async Task Editor_can_read_the_site(string method, string route)
    {
        var owner = await ApiFixture.SignUpAsync();
        var editor = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        await owner.AddMemberAsync(site, editor, SiteRole.Editor);

        var response = await SendAsync(editor.Client, method, route, site, editor.Id, editor.Email);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCaseSource(nameof(ReadRoutes))]
    [TestCaseSource(nameof(OwnerRoutes))]
    public async Task Anonymous_requests_are_rejected(string method, string route)
    {
        var owner = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();

        var response = await SendAsync(ApiFixture.Api.CreateClient(), method, route, site, owner.Id, owner.Email);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Listing_shows_only_my_sites()
    {
        var me = await ApiFixture.SignUpAsync();
        var someoneElse = await ApiFixture.SignUpAsync();
        var mine = await me.CreateSiteAsync();
        await someoneElse.CreateSiteAsync();

        var sites = await me.Client.GetFromJsonAsync<List<SiteDto>>("/api/sites");

        Assert.That(sites!.Select(s => s.Id), Is.EqualTo(new[] { mine.Id }));
        Assert.That(sites![0].Role, Is.EqualTo(SiteRole.Owner));
    }

    [Test]
    public async Task Deleted_account_loses_access_even_with_a_valid_token()
    {
        var owner = await ApiFixture.SignUpAsync();
        var editor = await ApiFixture.SignUpAsync();
        var site = await owner.CreateSiteAsync();
        await owner.AddMemberAsync(site, editor, SiteRole.Editor);

        await ApiFixture.QueryAsync(async db =>
            await new UserRepository(db).SoftDeleteAsync(await db.Users.SingleAsync(u => u.Id == editor.Id)));

        Assert.That((await editor.Client.GetAsync($"/api/sites/{site.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await editor.Client.GetAsync("/api/sites")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var create = await editor.Client.PostAsJsonAsync("/api/sites", new SiteSaveDto("New", TestUser.NewSlug()));
        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public void Every_route_with_a_site_id_checks_the_role()
    {
        var actions = ApiFixture.Api.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .Where(a => a.AttributeRouteInfo?.Template?.Contains("{" + RequireSiteRoleAttribute.RouteKey, StringComparison.OrdinalIgnoreCase) == true)
            .ToList();

        Assert.That(actions, Is.Not.Empty);
        Assert.That(actions.Where(a => !a.EndpointMetadata.OfType<RequireSiteRoleAttribute>().Any()).Select(a => a.DisplayName), Is.Empty);
    }
}
