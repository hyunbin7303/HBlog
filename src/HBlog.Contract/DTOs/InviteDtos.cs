#nullable enable
using System.ComponentModel.DataAnnotations;
using HBlog.Domain.Entities;

namespace HBlog.Contract.DTOs;

/// <param name="Name">Who it is for.</param>
/// <param name="Role">Role on this site. Null for someone who will start a site of their own.</param>
public record InviteCreateDto([Required, StringLength(Invite.NameMaxLength)] string Name, SiteRole? Role);

public record InviteDto(Guid Id, string Name, SiteRole? Role, DateTime ExpiresAt);

/// <param name="Token">Shown only this once.</param>
public record InviteCreatedDto(InviteDto Invite, string Token);

public record InviteTokenDto([Required, StringLength(200)] string Token);

/// <summary>What an invite link offers. Both are null when it only allows creating an account.</summary>
public record InviteOfferDto(string? SiteName, SiteRole? Role);

public record InviteAcceptedDto(Guid SiteId);
