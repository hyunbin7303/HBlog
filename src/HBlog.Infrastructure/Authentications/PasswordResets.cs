#nullable enable
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Authentications;

/// <summary>Reset links that an administrator creates and passes on, since the server sends no email.</summary>
public class PasswordResets(AppDbContext context, UserManager<User> users)
{
    private const string BadLink = "This link does not work. It may have been used, replaced or run out. Ask for a new one.";

    private IQueryable<PasswordReset> Open(string token)
    {
        var hash = Invite.Hash(token);
        var now = DateTime.UtcNow;
        return context.PasswordResets.Where(r => r.TokenHash == hash && r.UsedAt == null && r.ExpiresAt > now);
    }

    public async Task<ServiceResult<PasswordResetCreatedDto>> CreateAsync(string account, Guid adminId, CancellationToken ct)
    {
        account = account.Trim();
        var user = await users.FindByNameAsync(account) ?? await users.FindByEmailAsync(account);
        if (user is null || user.IsDeleted)
            return ServiceResult.Fail<PasswordResetCreatedDto>(ServiceError.NotFound, "No account has that username or email.");

        // Only the newest link works.
        await context.PasswordResets.Where(r => r.UserId == user.Id && r.UsedAt == null).ExecuteDeleteAsync(ct);
        var (reset, token) = PasswordReset.Create(user.Id, adminId);
        context.PasswordResets.Add(reset);
        await context.SaveChangesAsync(ct);
        return ServiceResult.Success(new PasswordResetCreatedDto(user.UserName!, user.Email, token, reset.ExpiresAt));
    }

    public async Task<ServiceResult<PasswordResetAccountDto>> CheckAsync(string token, CancellationToken ct)
    {
        var name = await Open(token)
            .Join(context.Users.Where(u => !u.IsDeleted), r => r.UserId, u => u.Id, (_, u) => u.UserName)
            .SingleOrDefaultAsync(ct);
        return name is null
            ? ServiceResult.Fail<PasswordResetAccountDto>(ServiceError.NotFound, BadLink)
            : ServiceResult.Success(new PasswordResetAccountDto(name));
    }

    /// <summary>Sets the password and uses up the link together, or does neither. Ends every session of the account.</summary>
    public async Task<ServiceResult> UseAsync(string token, string password, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var userId = await Open(token).Select(r => (Guid?)r.UserId).SingleOrDefaultAsync(ct);
        var now = DateTime.UtcNow;
        if (userId is null || await Open(token).ExecuteUpdateAsync(r => r.SetProperty(x => x.UsedAt, now), ct) == 0
            || await users.FindByIdAsync(userId.Value.ToString()) is not { IsDeleted: false } user)
            return ServiceResult.Fail(ServiceError.NotFound, BadLink);

        user.RefreshToken = null;
        // Also changes the security stamp, which tokens are checked against.
        var result = await users.RemovePasswordAsync(user);
        if (result.Succeeded) result = await users.AddPasswordAsync(user, password);
        if (!result.Succeeded)
            return ServiceResult.Fail(ServiceError.Invalid, string.Join(" ", result.Errors.Select(e => e.Description)));

        await transaction.CommitAsync(ct);
        return ServiceResult.Success();
    }
}
