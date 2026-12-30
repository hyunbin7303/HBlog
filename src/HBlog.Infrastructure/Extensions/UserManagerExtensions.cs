#nullable enable
using HBlog.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace HBlog.Infrastructure.Extensions;

public static class UserManagerExtensions
{
    /// <summary>
    /// An address is looked up as an email first, because a username can look like
    /// someone else's email address.
    /// </summary>
    public static async Task<User?> FindByNameOrEmailAsync(this UserManager<User> users, string? account)
    {
        account = account?.Trim();
        if (string.IsNullOrEmpty(account)) return null;
        return account.Contains('@')
            ? await users.FindByEmailAsync(account) ?? await users.FindByNameAsync(account)
            : await users.FindByNameAsync(account);
    }
}
