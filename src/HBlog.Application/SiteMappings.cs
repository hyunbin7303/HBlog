using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;

namespace HBlog.Application;

internal static class SiteMappings
{
    public static SiteDto ToDto(this Site site, SiteRole role)
        => new(site.Id, site.Name, site.Slug, role, site.CreatedAt, site.UpdatedAt);

    public static ApiKeyDto ToDto(this ApiKey key) => new(key.Id, key.Name, key.Value, key.CreatedAt, key.LastUsedAt);

    public static InviteDto ToDto(this Invite invite) => new(invite.Id, invite.Name, invite.Role, invite.ExpiresAt);
}
