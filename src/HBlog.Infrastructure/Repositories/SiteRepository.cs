using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class SiteRepository(AppDbContext context) : ISiteRepository
{
    public void Add(Site site) => context.Sites.Add(site);

    public Task<Site?> GetAsync(Guid siteId, CancellationToken ct)
        => context.Sites.Include(s => s.Memberships).SingleOrDefaultAsync(s => s.Id == siteId, ct);

    public Task<SiteRole?> GetRoleAsync(Guid siteId, Guid userId, CancellationToken ct)
        => context.Memberships
            .Where(m => m.SiteId == siteId && m.UserId == userId)
            .Select(m => (SiteRole?)m.Role)
            .SingleOrDefaultAsync(ct);

    public Task<List<Membership>> GetForUserAsync(Guid userId, CancellationToken ct)
        => context.Memberships.AsNoTracking()
            .Include(m => m.Site)
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Site.Name)
            .ToListAsync(ct);

    public Task<List<Membership>> GetMembersAsync(Guid siteId, CancellationToken ct)
        => context.Memberships.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.SiteId == siteId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

    public Task<bool> TrySaveAsync(CancellationToken ct) => context.TrySaveChangesAsync(ct);
}
