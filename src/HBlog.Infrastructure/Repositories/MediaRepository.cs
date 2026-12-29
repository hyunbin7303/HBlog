using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class MediaRepository(AppDbContext context) : IMediaRepository
{
    public void Add(MediaFile media) => context.Media.Add(media);
    public void Remove(MediaFile media) => context.Media.Remove(media);

    public Task<MediaFile?> GetAsync(Guid siteId, Guid mediaId, CancellationToken ct)
        => context.Media.SingleOrDefaultAsync(m => m.SiteId == siteId && m.Id == mediaId, ct);

    public Task<List<MediaFile>> GetManyAsync(Guid siteId, IReadOnlyCollection<Guid> mediaIds, CancellationToken ct)
        => context.Media.Where(m => m.SiteId == siteId && mediaIds.Contains(m.Id)).ToListAsync(ct);

    public async Task<(List<MediaFile> Items, int Total)> ListAsync(Guid siteId, int page, int pageSize, CancellationToken ct)
    {
        var media = context.Media.AsNoTracking().Where(m => m.SiteId == siteId);
        var items = await media.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, await media.CountAsync(ct));
    }

    public Task<List<string>> GetUsedInAsync(Guid siteId, Guid mediaId, CancellationToken ct)
    {
        var id = mediaId.ToString();
        return context.Entries
            .Where(e => e.SiteId == siteId && (e.Items.Any(i => i.PhotoId == mediaId) || e.Body.Contains(id)))
            .OrderBy(e => e.Title).Select(e => e.Title).Take(3).ToListAsync(ct);
    }

    public Task SaveAsync(CancellationToken ct) => context.SaveChangesAsync(ct);
}
