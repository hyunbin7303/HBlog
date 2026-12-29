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
}
