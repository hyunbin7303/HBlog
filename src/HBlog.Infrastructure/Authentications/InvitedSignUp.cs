#nullable enable
using System.Security.Cryptography;
using System.Text;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HBlog.Infrastructure.Authentications;

/// <summary>
/// The only way to create an account. Everyone needs an invite, except the very first
/// person on a new server, who uses the setup code from its configuration.
/// </summary>
public class InvitedSignUp(AppDbContext context, UserManager<User> users, IInviteRepository invites, ISiteRepository sites, IConfiguration config)
{
    public const string SetupCodeKey = "Registration:SetupCode";
    public const int SetupCodeMinLength = 16;
    public const string BadInvite = "This invite link does not work. It may have been used, cancelled or run out. Ask for a new one.";

    /// <summary>What the link offers, or null when it does not work.</summary>
    public async Task<InviteOfferDto?> CheckAsync(string token, CancellationToken ct)
    {
        if (await invites.FindOpenAsync(token, ct) is not { } invite)
            return await IsSetupCodeAsync(token, ct) ? new InviteOfferDto(null, null) : null;
        if (invite.Role is null)
            return new InviteOfferDto(null, null);
        var site = await sites.GetAsync(invite.SiteId, ct);
        return new InviteOfferDto(site!.Name, invite.Role);
    }

    /// <summary>Creates the account and uses up the invite together, or does neither.</summary>
    /// <param name="create">Creates the account itself. Runs only when the invite is good.</param>
    public async Task<IdentityResult> CreateAsync(User user, string? token, Func<Task<IdentityResult>> create, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var invite = string.IsNullOrWhiteSpace(token) ? null : await invites.FindOpenAsync(token, ct);
        var allowed = invite is not null
            ? await invites.TryUseAsync(invite.Id, ct)
            : token is not null && await IsSetupCodeAsync(token, ct);
        if (!allowed) return Failed(BadInvite);

        var result = await create();
        if (result.Succeeded) result = await users.AddToRoleAsync(user, "Member");
        // Whoever has the setup code runs the server.
        if (result.Succeeded && invite is null) result = await users.AddToRoleAsync(user, "Admin");
        if (!result.Succeeded) return result;

        if (invite?.Role is { } role)
        {
            (await sites.GetAsync(invite.SiteId, ct))!.AddMember(user.Id, role);
            await context.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return result;
    }

    /// <summary>Adds someone who already has an account to the site they were invited to.</summary>
    public async Task<ServiceResult<InviteAcceptedDto>> AcceptAsync(Guid userId, string token, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        if (await invites.FindOpenAsync(token, ct) is not { } invite)
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.NotFound, BadInvite);
        if (invite.Role is not { } role)
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.Conflict, "You already have an account, so you do not need this invite. It still works for someone else.");
        if (!await users.Users.AnyAsync(u => u.Id == userId && !u.IsDeleted, ct))
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.NotFound, "Account not found.");

        var site = (await sites.GetAsync(invite.SiteId, ct))!;
        if (site.Memberships.Any(m => m.UserId == userId))
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.Conflict, $"You are already a member of {site.Name}.");
        if (!await invites.TryUseAsync(invite.Id, ct))
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.NotFound, BadInvite);

        site.AddMember(userId, role);
        if (!await sites.TrySaveAsync(ct))
            return ServiceResult.Fail<InviteAcceptedDto>(ServiceError.Conflict, $"You are already a member of {site.Name}.");
        await transaction.CommitAsync(ct);
        return ServiceResult.Success(new InviteAcceptedDto(site.Id));
    }

    private async Task<bool> IsSetupCodeAsync(string token, CancellationToken ct)
    {
        var code = config[SetupCodeKey];
        // A short code could be guessed, so it counts as not set.
        return code is { Length: >= SetupCodeMinLength }
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), Encoding.UTF8.GetBytes(token))
            && !await users.Users.IgnoreQueryFilters().AnyAsync(ct);
    }

    private static IdentityResult Failed(string message) => IdentityResult.Failed(new IdentityError { Code = "Invite", Description = message });
}
