using System.Net;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace HBlog.IntegrationTests;

public class AccountTests
{
    /// <summary>OAuth sign-in links to existing accounts through this lookup.</summary>
    [Test]
    public async Task Registered_account_can_be_found_by_email()
    {
        var user = await ApiFixture.SignUpAsync();
        await using var scope = ApiFixture.Api.Services.CreateAsyncScope();

        var found = await scope.ServiceProvider.GetRequiredService<UserManager<User>>().FindByEmailAsync(user.Email);

        Assert.That(found?.Id, Is.EqualTo(user.Id));
    }

    [Test]
    public async Task People_sign_in_with_their_username_or_email()
    {
        var user = await ApiFixture.SignUpAsync();
        async Task<HttpStatusCode> SignIn(string name) => (await ApiFixture.Api.CreateClient()
            .PostAsJsonAsync("/api/account/login", new LoginDto { UserName = name, Password = ApiFixture.Password })).StatusCode;

        Assert.That(await SignIn(user.Name), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await SignIn($" {user.Email.ToUpperInvariant()} "), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await SignIn("nobody@example.com"), Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await SignIn(""), Is.EqualTo(HttpStatusCode.Unauthorized).Or.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Profiles_are_visible_only_to_their_owner()
    {
        var me = await ApiFixture.SignUpAsync();
        var other = await ApiFixture.SignUpAsync();

        Assert.That((await me.Client.GetAsync($"/api/users/{me.Name}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await me.Client.GetAsync($"/api/users/{other.Name}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
