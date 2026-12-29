#nullable enable
using HBlog.Application.Media;
using HBlog.Application.Queries.Public;
using HBlog.Contract.DTOs;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;
using HBlog.Infrastructure.Content;
using HBlog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HBlog.Infrastructure.Repositories;

public class PublicReader(AppDbContext context, IMediaStorage storage) : IPublicReader
{
    private IQueryable<Entry> Published(Guid siteId)
        => context.Entries.AsNoTracking().Where(e => e.SiteId == siteId && e.Status == EntryStatus.Published);

    public Task<PublicSiteDto> GetSiteAsync(Guid siteId, CancellationToken ct)
        => context.Sites.Where(s => s.Id == siteId).Select(s => new PublicSiteDto(s.Name, s.Slug.Value)).SingleAsync(ct);

    public async Task<PagedDto<PublicEntrySummaryDto>> ListAsync(Guid siteId, EntryType type, PublicListQuery query, CancellationToken ct)
    {
        var entries = Published(siteId).Where(e => e.Type == type);
        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            if (ReadSlug(query.Tag) is not { } tag) return new PagedDto<PublicEntrySummaryDto>([], 0, query.Page, query.PageSize);
            entries = entries.Where(e => e.Tags.Any(t => t.Slug.Equals(tag)));
        }
        entries = entries.WhereTitleContains(query.Search);

        var total = await entries.CountAsync(ct);
        var rows = await entries
            .OrderByDescending(e => e.PublishedAt).ThenByDescending(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(e => new
            {
                Slug = e.Slug.Value, e.Title, e.Excerpt, e.PublishedAt, e.UpdatedAt,
                Cover = e.Items.Where(i => i.PhotoId != null).OrderBy(i => i.Position).Select(i => i.Photo).FirstOrDefault(),
                Tags = e.Tags.OrderBy(t => t.Name).Select(t => new PublicEntryTagDto(t.Name, t.Slug.Value)).ToList(),
            })
            .ToListAsync(ct);
        var items = rows.ConvertAll(e => new PublicEntrySummaryDto(
            e.Slug, e.Title, e.Excerpt, e.PublishedAt!.Value, e.UpdatedAt, ToPhoto(e.Cover), e.Tags));
        return new PagedDto<PublicEntrySummaryDto>(items, total, query.Page, query.PageSize);
    }

    public async Task<PublicEntryDto?> GetAsync(Guid siteId, EntryType type, string slug, CancellationToken ct)
    {
        if (ReadSlug(slug) is not { } wanted) return null;
        var entry = await Published(siteId)
            .Include(e => e.Items).ThenInclude(i => i.Photo)
            .Include(e => e.Tags)
            .AsSplitQuery()
            .SingleOrDefaultAsync(e => e.Type == type && e.Slug.Equals(wanted), ct);
        if (entry is null) return null;

        var items = entry.Items.OrderBy(i => i.Position).Select(i => new PublicItemDto(
            i.Video is null ? PublicItemKind.Photo : PublicItemKind.Video,
            i.Caption ?? string.Empty,
            ToPhoto(i.Photo),
            i.Video is { } v ? new PublicVideoDto(v.Provider, v.Url, v.EmbedUrl) : null)).ToList();
        return new PublicEntryDto(
            entry.Slug, entry.Title, entry.Excerpt, entry.PublishedAt!.Value, entry.UpdatedAt,
            items.Find(i => i.Photo is not null)?.Photo,
            entry.Tags.OrderBy(t => t.Name).Select(t => new PublicEntryTagDto(t.Name, t.Slug)).ToList(),
            MarkdownRenderer.ToHtml(entry.Body), entry.Body, items);
    }

    public async Task<IReadOnlyList<PublicTagDto>> ListTagsAsync(Guid siteId, CancellationToken ct)
        => await context.Tags.AsNoTracking()
            .Where(t => t.SiteId == siteId && t.Entries.Any(e => e.Status == EntryStatus.Published))
            .OrderBy(t => t.Name)
            .Select(t => new PublicTagDto(t.Name, t.Slug.Value,
                t.Entries.Count(e => e.Status == EntryStatus.Published && e.Type == EntryType.Post),
                t.Entries.Count(e => e.Status == EntryStatus.Published && e.Type == EntryType.Gallery)))
            .ToListAsync(ct);

    private PublicPhotoDto? ToPhoto(MediaFile? media)
    {
        if (media is null) return null;
        var photo = media.ToDto(storage);
        return new PublicPhotoDto(photo.Url, photo.Width, photo.Height, photo.Alt, photo.Sizes);
    }

    /// <summary>Null for text that could never be a slug, which therefore matches nothing.</summary>
    private static Slug? ReadSlug(string text)
    {
        try
        {
            return Slug.FromValue(text);
        }
        catch (DomainException)
        {
            return null;
        }
    }
}
