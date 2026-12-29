using HBlog.Application.Media;
using HBlog.Application.Queries.Entries;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class EntryReader(AppDbContext context, IMediaStorage storage) : IEntryReader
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
        entries = entries.WhereTitleContains(query.Search);

        var total = await entries.CountAsync(ct);
        var rows = await entries
            .OrderByDescending(e => e.PublishedAt ?? e.CreatedAt).ThenByDescending(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(e => new
            {
                e.Id, e.Type, e.Title, Slug = e.Slug.Value, e.Excerpt, e.Status, e.PublishedAt, e.CreatedAt, e.UpdatedAt,
                Cover = e.Items.Where(i => i.PhotoId != null).OrderBy(i => i.Position).Select(i => i.Photo).FirstOrDefault(),
                Tags = e.Tags.OrderBy(t => t.Name).Select(t => new EntryTagDto(t.Name, t.Slug.Value)).ToList(),
            })
            .ToListAsync(ct);

        var items = rows.ConvertAll(e => new EntrySummaryDto(
            e.Id, e.Type, e.Title, e.Slug, e.Excerpt, e.Status, e.PublishedAt, e.CreatedAt, e.UpdatedAt,
            e.Cover?.ToDto(storage), e.Tags));

        return new PagedDto<EntrySummaryDto>(items, total, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<TagDto>> ListTagsAsync(Guid siteId, CancellationToken ct)
        => await context.Tags.AsNoTracking()
            .Where(t => t.SiteId == siteId)
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name, t.Slug.Value, t.Entries.Count))
            .ToListAsync(ct);
}

internal static class EntryQueryExtensions
{
    public static IQueryable<Entry> WhereTitleContains(this IQueryable<Entry> entries, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return entries;
        var text = search.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        return entries.Where(e => EF.Functions.ILike(e.Title, $"%{text}%", @"\"));
    }
}
