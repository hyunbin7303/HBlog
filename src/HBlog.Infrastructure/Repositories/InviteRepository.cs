#nullable enable
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class InviteRepository(AppDbContext context) : IInviteRepository
{
    private IQueryable<Invite> Open()
    {
        var now = DateTime.UtcNow;
        return context.Invites.Where(i => i.UsedAt == null && i.ExpiresAt > now);
    }

    public Task<List<Invite>> ListOpenAsync(Guid siteId, CancellationToken ct)
        => Open().AsNoTracking().Where(i => i.SiteId == siteId).OrderByDescending(i => i.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(Invite invite, CancellationToken ct)
    {
        context.Invites.Add(invite);
        await context.SaveChangesAsync(ct);
    }

    public async Task<bool> CancelAsync(Guid siteId, Guid inviteId, CancellationToken ct)
        => await Open().Where(i => i.SiteId == siteId && i.Id == inviteId).ExecuteDeleteAsync(ct) > 0;

    public Task<Invite?> FindOpenAsync(string token, CancellationToken ct)
    {
        var hash = Invite.Hash(token);
        return Open().AsNoTracking().SingleOrDefaultAsync(i => i.TokenHash == hash, ct);
    }

    public async Task<bool> TryUseAsync(Guid inviteId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await Open().Where(i => i.Id == inviteId).ExecuteUpdateAsync(i => i.SetProperty(x => x.UsedAt, now), ct) > 0;
    }
}
