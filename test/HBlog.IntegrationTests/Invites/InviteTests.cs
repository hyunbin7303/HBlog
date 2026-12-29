using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Contract.DTOs.OAuth;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Authentications;
using HBlog.Infrastructure.Authentications.OAuth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Invites;

public class InviteTests
{
    private static string NewName() => "i" + Guid.NewGuid().ToString("N")[..12];

    private static async Task<(TestUser Owner, SiteDto Site)> StartAsync()
    {
        var owner = await ApiFixture.SignUpAsync();
        return (owner, await owner.CreateSiteAsync());
    }

    private static async Task<InviteCreatedDto> InviteAsync(TestUser owner, SiteDto site, SiteRole? role = SiteRole.Editor)
    {
        var response = await owner.Client.PostAsJsonAsync($"/api/sites/{site.Id}/invites", new InviteCreateDto("Anna", role));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InviteCreatedDto>())!;
    }

    private static Task<HttpResponseMessage> RegisterAsync(string? token, string? name = null, HttpClient? client = null)
        => (client ?? ApiFixture.Api.CreateClient()).PostAsJsonAsync("/api/account/register", ApiFixture.Registration(name ?? NewName(), token));

    private static Task<HttpResponseMessage> CheckAsync(string token)
        => ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/invites/check", new InviteTokenDto(token));

    private static Task<bool> ExistsAsync(string name) => ApiFixture.QueryAsync(db => db.Users.AnyAsync(u => u.UserName == name));

    [TestCase(null)]
    [TestCase("")]
    [TestCase("made-up")]
    public async Task Nobody_registers_without_an_invite(string? token)
    {
        var name = NewName();
        Assert.That((await RegisterAsync(token, name)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ExistsAsync(name), Is.False);
    }

    [Test]
    public async Task An_invited_person_joins_the_site_once()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);
        var name = NewName();

        var offer = await (await CheckAsync(invite.Token)).Content.ReadFromJsonAsync<InviteOfferDto>();
        Assert.That(offer, Is.EqualTo(new InviteOfferDto(site.Name, SiteRole.Editor)));
        Assert.That((await RegisterAsync(invite.Token, name)).StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var members = await owner.Client.GetFromJsonAsync<List<MemberDto>>($"/api/sites/{site.Id}/members");
        Assert.That(members!.Single(m => m.UserName == name).Role, Is.EqualTo(SiteRole.Editor));
        Assert.That(await owner.Client.GetFromJsonAsync<List<InviteDto>>($"/api/sites/{site.Id}/invites"), Is.Empty);
        Assert.That((await RegisterAsync(invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await CheckAsync(invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task An_invite_to_start_your_own_site_gives_no_access_to_the_senders()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site, role: null);
        var name = NewName();

        Assert.That(await (await CheckAsync(invite.Token)).Content.ReadFromJsonAsync<InviteOfferDto>(), Is.EqualTo(new InviteOfferDto(null, null)));
        (await RegisterAsync(invite.Token, name)).EnsureSuccessStatusCode();
        Assert.That((await owner.Client.GetFromJsonAsync<List<MemberDto>>($"/api/sites/{site.Id}/members"))!.Select(m => m.UserName), Is.EqualTo(new[] { owner.Name }));
    }

    [Test]
    public async Task Two_people_racing_for_one_invite_make_one_account()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RegisterAsync(invite.Token)));

        Assert.That(results.Count(r => r.StatusCode == HttpStatusCode.Created), Is.EqualTo(1));
        Assert.That((await owner.Client.GetFromJsonAsync<List<MemberDto>>($"/api/sites/{site.Id}/members"))!, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task A_failed_registration_does_not_use_up_the_invite()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);
        var weak = ApiFixture.Registration(NewName(), invite.Token);
        weak.Password = "alllowercase";

        Assert.That((await ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/account/register", weak)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await RegisterAsync(invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task Cancelled_and_expired_invites_do_not_work()
    {
        var (owner, site) = await StartAsync();
        var cancelled = await InviteAsync(owner, site);
        var expired = await InviteAsync(owner, site);
        (await owner.Client.DeleteAsync($"/api/sites/{site.Id}/invites/{cancelled.Invite.Id}")).EnsureSuccessStatusCode();
        await ApiFixture.QueryAsync(db => db.Invites.Where(i => i.Id == expired.Invite.Id)
            .ExecuteUpdateAsync(i => i.SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddMinutes(-1))));

        foreach (var invite in new[] { cancelled, expired })
            Assert.That((await RegisterAsync(invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Someone_with_an_account_can_accept()
    {
        var (owner, site) = await StartAsync();
        var friend = await ApiFixture.SignUpAsync();
        var invite = await InviteAsync(owner, site);
        Task<HttpResponseMessage> Accept(TestUser user, string token) => user.Client.PostAsJsonAsync("/api/invites/accept", new InviteTokenDto(token));

        Assert.That((await Accept(owner, invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "already a member, so not used up");
        Assert.That((await Accept(friend, invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await friend.Client.GetFromJsonAsync<SiteDto>($"/api/sites/{site.Id}"))!.Role, Is.EqualTo(SiteRole.Editor));
        Assert.That((await Accept(await ApiFixture.SignUpAsync(), invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/invites/accept", new InviteTokenDto("x"))).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Only_owners_of_the_site_handle_its_invites()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);
        var editor = await ApiFixture.SignUpAsync();
        await owner.AddMemberAsync(site, editor, SiteRole.Editor);
        var (stranger, strangersSite) = await StartAsync();
        var path = $"/api/sites/{site.Id}/invites";

        Assert.That((await editor.Client.GetAsync(path)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await editor.Client.PostAsJsonAsync(path, new InviteCreateDto("x", SiteRole.Owner))).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await stranger.Client.GetAsync(path)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await stranger.Client.DeleteAsync($"/api/sites/{strangersSite.Id}/invites/{invite.Invite.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await CheckAsync(invite.Token)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task The_link_cannot_be_read_back()
    {
        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);

        Assert.That(await owner.Client.GetStringAsync($"/api/sites/{site.Id}/invites"), Does.Not.Contain(invite.Token));
        Assert.That(await ApiFixture.QueryAsync(db => db.Invites.Where(i => i.Id == invite.Invite.Id).Select(i => i.TokenHash).SingleAsync()), Is.Not.EqualTo(invite.Token));
    }

    [Test]
    public async Task Google_and_Apple_sign_up_needs_an_invite_too()
    {
        var name = NewName();
        await using var scope = ApiFixture.Api.Services.CreateAsyncScope();
        var ticket = scope.ServiceProvider.GetRequiredService<IOAuthTicketService>()
            .Issue(new ExternalIdentity("Google", name, $"{name}@example.com", true, "Anna", "Lee"));
        Task<HttpResponseMessage> Complete(string? token) => ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/account/oauth/complete",
            new OAuthCompleteDto { OAuthTicket = ticket, UserName = name, FirstName = "Anna", LastName = "Lee", Email = $"{name}@example.com", InviteToken = token });

        Assert.That((await Complete(null)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ExistsAsync(name), Is.False);

        var (owner, site) = await StartAsync();
        var invite = await InviteAsync(owner, site);
        var account = await (await Complete(invite.Token)).Content.ReadFromJsonAsync<AccountDto>();
        var client = ApiFixture.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", account!.Token);
        Assert.That((await client.GetAsync($"/api/sites/{site.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await Complete(null)).StatusCode, Is.EqualTo(HttpStatusCode.OK), "signing in again needs no invite");
    }

    [Test]
    public async Task The_setup_code_stops_working_once_there_is_an_account()
    {
        const string code = "a-long-enough-setup-code";
        await using var api = ApiFixture.Api.WithWebHostBuilder(b => b.UseSetting(InvitedSignUp.SetupCodeKey, code));
        Assert.That((await RegisterAsync(code, client: api.CreateClient())).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Passwords_work_on_a_server_without_Google_and_Apple_settings()
    {
        await using var api = ApiFixture.Api.WithWebHostBuilder(b => b.UseSetting("OAuthTicket:SigningKey", ""));
        var user = await ApiFixture.SignUpAsync();
        var login = await api.CreateClient().PostAsJsonAsync("/api/account/login", new LoginDto { UserName = user.Name, Password = ApiFixture.Password });
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
