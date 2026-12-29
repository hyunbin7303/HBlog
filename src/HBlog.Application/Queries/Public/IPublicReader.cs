#nullable enable
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;

namespace HBlog.Application.Queries.Public;

/// <summary>Everything the outside world can read. Drafts never come out of here.</summary>
public interface IPublicReader
{
    Task<PublicSiteDto> GetSiteAsync(Guid siteId, CancellationToken ct);
    Task<PagedDto<PublicEntrySummaryDto>> ListAsync(Guid siteId, EntryType type, PublicListQuery query, CancellationToken ct);
    Task<PublicEntryDto?> GetAsync(Guid siteId, EntryType type, string slug, CancellationToken ct);
    Task<IReadOnlyList<PublicTagDto>> ListTagsAsync(Guid siteId, CancellationToken ct);
}
