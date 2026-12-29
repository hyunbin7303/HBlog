using HBlog.Contract.DTOs;

namespace HBlog.Application.Queries.Entries;

/// <summary>Read-only lists that load just the columns they show.</summary>
public interface IEntryReader
{
    Task<PagedDto<EntrySummaryDto>> ListAsync(Guid siteId, EntryListQuery query, CancellationToken ct);
    Task<IReadOnlyList<TagDto>> ListTagsAsync(Guid siteId, CancellationToken ct);
}
