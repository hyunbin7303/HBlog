using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace HBlog.IntegrationTests;

public class PasswordResetTests
{
    private const string NewPassword = "Changed5678";

    private static async Task<(HttpStatusCode Status, AccountDto? Account)> LoginAsync(string name, string password)
    {
        var response = await ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/account/login", new LoginDto { UserName = name, Password = password });
        return (response.StatusCode, response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccountDto>() : null);
    }

    /// <summary>The first sample user is the administrator.</summary>
    private static async Task<HttpClient> AdminAsync()
    {
        var (_, account) = await LoginAsync("hyunbin7303", "Testing#1234!");
        Assert.That(account!.IsAdmin, Is.True);
        var client = ApiFixture.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", account.Token);
        return client;
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, string account)
        => client.PostAsJsonAsync("/api/admin/password-resets", new PasswordResetCreateDto(account));

    private static async Task<string> LinkAsync(HttpClient admin, string account)
        => (await (await CreateAsync(admin, account)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<PasswordResetCreatedDto>())!.Token;

    private static Task<HttpResponseMessage> UseAsync(string token, string password = NewPassword)
        => ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/password-resets/use", new PasswordResetUseDto(token, password));

    [Test]
    public async Task A_link_changes_the_password_once_and_ends_old_sessions()
    {
        var user = await ApiFixture.SignUpAsync();
        var (_, before) = await LoginAsync(user.Name, ApiFixture.Password);
        var token = await LinkAsync(await AdminAsync(), user.Email);

        var check = await ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/password-resets/check", new PasswordResetTokenDto(token));
        Assert.That((await check.Content.ReadFromJsonAsync<PasswordResetAccountDto>())!.UserName, Is.EqualTo(user.Name));
        Assert.That((await user.Client.GetAsync("/api/sites")).StatusCode, Is.EqualTo(HttpStatusCode.OK), "a link alone changes nothing");
        Assert.That((await UseAsync(token)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That((await LoginAsync(user.Name, ApiFixture.Password)).Status, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await LoginAsync(user.Name, NewPassword)).Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await user.Client.GetAsync("/api/sites")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var refresh = await ApiFixture.Api.CreateClient().PostAsJsonAsync("/api/account/refresh", new RefreshTokenDto(before!.Token, before.RefreshToken));
        Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await UseAsync(token, "Another5678")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Only_administrators_create_links()
    {
        var owner = await ApiFixture.SignUpAsync();
        var member = await ApiFixture.SignUpAsync();
        await owner.AddMemberAsync(await owner.CreateSiteAsync(), member, SiteRole.Editor);

        Assert.That((await CreateAsync(owner.Client, member.Name)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await CreateAsync(ApiFixture.Api.CreateClient(), member.Name)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await LoginAsync(owner.Name, ApiFixture.Password)).Account!.IsAdmin, Is.False);
        Assert.That((await CreateAsync(await AdminAsync(), "nobody")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Replaced_expired_and_made_up_links_do_not_work()
    {
        var admin = await AdminAsync();
        var user = await ApiFixture.SignUpAsync();
        var replaced = await LinkAsync(admin, user.Name);
        var expired = await LinkAsync(admin, user.Name);
        await ApiFixture.QueryAsync(db => db.PasswordResets.Where(r => r.UserId == user.Id)
            .ExecuteUpdateAsync(r => r.SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddMinutes(-1))));

        foreach (var token in new[] { replaced, expired, "made-up" })
            Assert.That((await UseAsync(token)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await LoginAsync(user.Name, ApiFixture.Password)).Status, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task A_weak_password_keeps_the_old_one_and_the_link()
    {
        var user = await ApiFixture.SignUpAsync();
        var token = await LinkAsync(await AdminAsync(), user.Name);

        Assert.That((await UseAsync(token, "alllowercase")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await LoginAsync(user.Name, ApiFixture.Password)).Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await UseAsync(token)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [Test]
    public async Task Refreshing_keeps_the_session_working()
    {
        var user = await ApiFixture.SignUpAsync();
        var (_, account) = await LoginAsync(user.Name, ApiFixture.Password);
        var client = ApiFixture.Api.CreateClient();
        var refreshed = await (await client.PostAsJsonAsync("/api/account/refresh", new RefreshTokenDto(account!.Token, account.RefreshToken))).Content.ReadFromJsonAsync<AccountDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed!.Token);
        Assert.That((await client.GetAsync("/api/sites")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
