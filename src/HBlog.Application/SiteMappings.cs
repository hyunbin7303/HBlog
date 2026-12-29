using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;

namespace HBlog.Application;

internal static class SiteMappings
{
    public static SiteDto ToDto(this Site site, SiteRole role)
        => new(site.Id, site.Name, site.Slug, role, site.CreatedAt, site.UpdatedAt);
}
