#nullable enable
using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Repositories;

/// <summary>Every lookup takes the site id, so content of another site is never found.</summary>
public interface IEntryRepository
{
    void Add(Entry entry);
    void Remove(Entry entry);
    void Remove(Tag tag);

    /// <summary>Loads an entry with its items, tags and author, tracked for changes.</summary>
    Task<Entry?> GetAsync(Guid siteId, Guid entryId, CancellationToken ct);
    Task<bool> SlugExistsAsync(Guid siteId, EntryType type, Slug slug, CancellationToken ct);
    Task<Tag?> GetTagAsync(Guid siteId, Guid tagId, CancellationToken ct);
    Task<List<Tag>> GetTagsAsync(Guid siteId, IReadOnlyCollection<Slug> slugs, CancellationToken ct);

    /// <returns>False when another record already uses the same unique value.</returns>
    Task<bool> TrySaveAsync(CancellationToken ct);
}
