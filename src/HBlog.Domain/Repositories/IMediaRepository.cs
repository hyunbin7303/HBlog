#nullable enable
using HBlog.Domain.Entities;

namespace HBlog.Domain.Repositories;

/// <summary>Every lookup takes the site id, so another site's photos are never found.</summary>
public interface IMediaRepository
{
    void Add(MediaFile media);
    void Remove(MediaFile media);
    Task<MediaFile?> GetAsync(Guid siteId, Guid mediaId, CancellationToken ct);
    Task<List<MediaFile>> GetManyAsync(Guid siteId, IReadOnlyCollection<Guid> mediaIds, CancellationToken ct);
    Task<(List<MediaFile> Items, int Total)> ListAsync(Guid siteId, int page, int pageSize, CancellationToken ct);

    /// <summary>Titles of a few entries that show the photo, in their items or their text.</summary>
    Task<List<string>> GetUsedInAsync(Guid siteId, Guid mediaId, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
