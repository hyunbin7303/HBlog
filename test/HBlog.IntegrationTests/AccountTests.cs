using System.Net;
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
    public async Task Profiles_are_visible_only_to_their_owner()
    {
        var me = await ApiFixture.SignUpAsync();
        var other = await ApiFixture.SignUpAsync();

        Assert.That((await me.Client.GetAsync($"/api/users/{me.Name}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await me.Client.GetAsync($"/api/users/{other.Name}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
