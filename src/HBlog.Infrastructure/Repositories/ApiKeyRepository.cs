#nullable enable
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class ApiKeyRepository(AppDbContext context) : IApiKeyRepository
{
    public Task<List<ApiKey>> ListAsync(Guid siteId, CancellationToken ct)
        => context.ApiKeys.AsNoTracking().Where(k => k.SiteId == siteId).OrderBy(k => k.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(ApiKey key, CancellationToken ct)
    {
        context.ApiKeys.Add(key);
        await context.SaveChangesAsync(ct);
    }

    public async Task<bool> RemoveAsync(Guid siteId, Guid keyId, CancellationToken ct)
        => await context.ApiKeys.Where(k => k.SiteId == siteId && k.Id == keyId).ExecuteDeleteAsync(ct) > 0;

    public async Task<ApiKeyAccess?> UseAsync(string value, bool countAsUse, CancellationToken ct)
    {
        var found = await context.ApiKeys
            .Where(k => k.Value == value)
            .Join(context.Sites, k => k.SiteId, s => s.Id, (k, s) => new { k.Id, k.LastUsedAt, k.SiteId, s.AllowedOrigins })
            .SingleOrDefaultAsync(ct);
        if (found is null) return null;

        // Once an hour is precise enough and saves a write on every page view.
        var now = DateTime.UtcNow;
        if (countAsUse && (found.LastUsedAt is null || found.LastUsedAt < now.AddHours(-1)))
            await context.ApiKeys.Where(k => k.Id == found.Id).ExecuteUpdateAsync(k => k.SetProperty(x => x.LastUsedAt, now), ct);

        return new ApiKeyAccess(found.SiteId, found.AllowedOrigins);
    }
}
