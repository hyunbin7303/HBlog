#nullable enable
using HBlog.Domain.Entities;

namespace HBlog.Domain.Repositories;

public interface ISiteRepository
{
    void Add(Site site);

    /// <summary>Loads a site with its memberships, tracked for changes.</summary>
    Task<Site?> GetAsync(Guid siteId, CancellationToken ct);

    /// <summary>The user's role on the site, or null when they are not a member.</summary>
    Task<SiteRole?> GetRoleAsync(Guid siteId, Guid userId, CancellationToken ct);

    /// <summary>The user's memberships, with each site loaded.</summary>
    Task<List<Membership>> GetForUserAsync(Guid userId, CancellationToken ct);

    /// <summary>The site's memberships, with each user loaded.</summary>
    Task<List<Membership>> GetMembersAsync(Guid siteId, CancellationToken ct);

    /// <returns>False when another record already uses the same unique value.</returns>
    Task<bool> TrySaveAsync(CancellationToken ct);
}
