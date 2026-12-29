using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Domain.ValueObjects;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class EntryRepository(AppDbContext context) : IEntryRepository
{
    public void Add(Entry entry) => context.Entries.Add(entry);
    public void Remove(Entry entry) => context.Entries.Remove(entry);
    public void Remove(Tag tag) => context.Tags.Remove(tag);

    public Task<Entry?> GetAsync(Guid siteId, Guid entryId, CancellationToken ct)
        => context.Entries
            .Include(e => e.Items).ThenInclude(i => i.Photo)
            .Include(e => e.Tags)
            .Include(e => e.Author)
            .AsSplitQuery()
            .SingleOrDefaultAsync(e => e.SiteId == siteId && e.Id == entryId, ct);

    public Task<bool> SlugExistsAsync(Guid siteId, EntryType type, Slug slug, CancellationToken ct)
        => context.Entries.AnyAsync(e => e.SiteId == siteId && e.Type == type && e.Slug.Equals(slug), ct);

    public Task<Tag?> GetTagAsync(Guid siteId, Guid tagId, CancellationToken ct)
        => context.Tags.SingleOrDefaultAsync(t => t.SiteId == siteId && t.Id == tagId, ct);

    public Task<List<Tag>> GetTagsAsync(Guid siteId, IReadOnlyCollection<Slug> slugs, CancellationToken ct)
        => context.Tags.Where(t => t.SiteId == siteId && slugs.Contains(t.Slug)).ToListAsync(ct);

    public Task<bool> TrySaveAsync(CancellationToken ct) => context.TrySaveChangesAsync(ct);
}
