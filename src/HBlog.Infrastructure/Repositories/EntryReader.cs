using HBlog.Application.Queries.Entries;
using HBlog.Contract.DTOs;
using HBlog.Domain.ValueObjects;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class EntryReader(AppDbContext context) : IEntryReader
{
    public async Task<PagedDto<EntrySummaryDto>> ListAsync(Guid siteId, EntryListQuery query, CancellationToken ct)
    {
        var entries = context.Entries.AsNoTracking().Where(e => e.SiteId == siteId);

        if (query.Type is { } type) entries = entries.Where(e => e.Type == type);
        if (query.Status is { } status) entries = entries.Where(e => e.Status == status);
        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var tag = Slug.FromValue(query.Tag);
            entries = entries.Where(e => e.Tags.Any(t => t.Slug.Equals(tag)));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
            entries = entries.Where(e => EF.Functions.ILike(e.Title, $"%{text}%", @"\"));
        }

        var total = await entries.CountAsync(ct);
        var items = await entries
            .OrderByDescending(e => e.PublishedAt ?? e.CreatedAt).ThenByDescending(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(e => new EntrySummaryDto(
                e.Id, e.Type, e.Title, e.Slug.Value, e.Excerpt, e.Status, e.PublishedAt, e.CreatedAt, e.UpdatedAt,
                e.Tags.OrderBy(t => t.Name).Select(t => new EntryTagDto(t.Name, t.Slug.Value)).ToList()))
            .ToListAsync(ct);

        return new PagedDto<EntrySummaryDto>(items, total, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<TagDto>> ListTagsAsync(Guid siteId, CancellationToken ct)
        => await context.Tags.AsNoTracking()
            .Where(t => t.SiteId == siteId)
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name, t.Slug.Value, t.Entries.Count))
            .ToListAsync(ct);
}
