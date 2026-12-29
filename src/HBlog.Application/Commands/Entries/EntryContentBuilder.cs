using HBlog.Contract.DTOs;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Domain.ValueObjects;

namespace HBlog.Application.Commands.Entries;

internal static class EntryContentBuilder
{
    public const string ConflictMessage = "That slug is already in use, or someone else saved at the same time. Please try again.";

    public static async Task<EntryContent> BuildAsync(
        this IEntryRepository entries, IMediaRepository media, Guid siteId, EntrySaveDto dto, CancellationToken ct)
    {
        var wanted = (dto.Items ?? []).Where(i => i is not null).ToList();
        if (wanted.Count > Entry.MaxItems)
            throw new DomainException($"An entry can hold up to {Entry.MaxItems} items");

        var photoIds = wanted.Where(i => i.MediaId is not null).Select(i => i.MediaId!.Value).Distinct().ToList();
        var photos = photoIds.Count == 0 ? [] : (await media.GetManyAsync(siteId, photoIds, ct)).ToDictionary(m => m.Id);
        if (photos.Count != photoIds.Count)
            throw new DomainException("A photo was not found in this site's library");

        var items = wanted.ConvertAll(i => new EntryItemContent(
            i.MediaId is { } id ? photos[id] : null,
            string.IsNullOrWhiteSpace(i.VideoUrl) ? null : VideoLink.Parse(i.VideoUrl),
            i.Caption));
        return new EntryContent(dto.Title, dto.Excerpt, dto.Body, items, await entries.ResolveTagsAsync(siteId, dto.Tags ?? [], ct));
    }

    /// <summary>Reuses the site's tags where they exist and creates the rest.</summary>
    private static async Task<List<Tag>> ResolveTagsAsync(this IEntryRepository entries, Guid siteId, List<string> names, CancellationToken ct)
    {
        if (names.Count > Entry.MaxTags)
            throw new DomainException($"An entry can have up to {Entry.MaxTags} tags");

        var wanted = names.Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => Tag.Create(siteId, n))
            .DistinctBy(t => t.Slug)
            .ToList();
        if (wanted.Count == 0) return wanted;

        var existing = (await entries.GetTagsAsync(siteId, wanted.ConvertAll(t => t.Slug), ct)).ToDictionary(t => t.Slug);
        return wanted.ConvertAll(t => existing.GetValueOrDefault(t.Slug, t));
    }

    /// <summary>Makes a free slug from the title, adding a number when it is taken.</summary>
    public static async Task<Slug> FreeSlugAsync(this IEntryRepository entries, Guid siteId, EntryType type, string title, CancellationToken ct)
    {
        // A title can consist only of emoji or punctuation.
        var source = title.Any(char.IsLetterOrDigit) ? title : type.ToString();
        var slug = Slug.FromString(source);

        for (var n = 2; await entries.SlugExistsAsync(siteId, type, slug, ct); n++)
        {
            // After a few tries stop counting, so repeated titles do not cost ever more queries.
            var suffix = n <= 10 ? $"-{n}" : $"-{Guid.NewGuid():N}"[..9];
            var stem = Slug.FromString(source).Value;
            slug = Slug.FromString(stem[..Math.Min(stem.Length, Slug.MaxLength - suffix.Length)] + suffix);
        }
        return slug;
    }
}
