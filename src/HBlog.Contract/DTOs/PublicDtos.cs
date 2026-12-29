#nullable enable
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HBlog.Contract.DTOs;

// Other people's websites depend on these. Add to them, but never rename or remove anything.

/// <summary>The site the key belongs to.</summary>
public record PublicSiteDto(string Name, string Slug);

/// <summary>A tag used by at least one published post or gallery.</summary>
/// <param name="Slug">Pass this as the tag filter.</param>
public record PublicTagDto(string Name, string Slug, int PostCount, int GalleryCount);

/// <summary>A photo in several sizes.</summary>
/// <param name="Url">The largest version.</param>
/// <param name="Alt">Describes the photo for people who cannot see it. Can be empty.</param>
/// <param name="Sizes">Every version, smallest first. Use them for srcset, with width as the "w" value.</param>
public record PublicPhotoDto(string Url, int Width, int Height, string Alt, IReadOnlyList<MediaSizeDto> Sizes);

/// <summary>A YouTube or Vimeo video.</summary>
/// <param name="Url">The video's own page.</param>
/// <param name="EmbedUrl">Use as the src of an iframe.</param>
public record PublicVideoDto(string Provider, string Url, string EmbedUrl);

[JsonConverter(typeof(JsonStringEnumConverter<PublicItemKind>))]
public enum PublicItemKind
{
    [JsonStringEnumMemberName("photo")] Photo,
    [JsonStringEnumMemberName("video")] Video,
}

/// <summary>A photo or video that belongs to a post or gallery.</summary>
/// <param name="Kind">Says which of photo and video is set. The other one is null.</param>
/// <param name="Caption">Can be empty.</param>
public record PublicItemDto(PublicItemKind Kind, string Caption, PublicPhotoDto? Photo, PublicVideoDto? Video);

public record PublicEntryTagDto(string Name, string Slug);

/// <summary>A post or gallery in a list.</summary>
/// <param name="Slug">Identifies it in web addresses. Can contain letters of any alphabet, so encode it in URLs.</param>
/// <param name="Excerpt">A short summary as plain text. Can be empty.</param>
/// <param name="Cover">The first photo among its items, or null.</param>
public record PublicEntrySummaryDto(
    string Slug, string Title, string Excerpt, DateTime PublishedAt, DateTime UpdatedAt,
    PublicPhotoDto? Cover, IReadOnlyList<PublicEntryTagDto> Tags);

/// <summary>A complete post or gallery.</summary>
/// <param name="Slug">Identifies it in web addresses. Can contain letters of any alphabet, so encode it in URLs.</param>
/// <param name="Excerpt">A short summary as plain text. Can be empty.</param>
/// <param name="Cover">The first photo among its items, or null.</param>
/// <param name="Html">The text as clean HTML without scripts, ready to insert into a page. Can be empty.</param>
/// <param name="Markdown">The same text as it was written.</param>
/// <param name="Items">Photos and videos in display order. They are not part of the text, so show them as well.</param>
public record PublicEntryDto(
    string Slug, string Title, string Excerpt, DateTime PublishedAt, DateTime UpdatedAt,
    PublicPhotoDto? Cover, IReadOnlyList<PublicEntryTagDto> Tags,
    string Html, string Markdown, IReadOnlyList<PublicItemDto> Items);

public record PublicListQuery : PageQuery
{
    /// <summary>Only entries with this tag. Takes the tag's slug.</summary>
    [StringLength(200)]
    public string? Tag { get; init; }

    /// <summary>Only entries with this text in the title.</summary>
    [StringLength(100)]
    public string? Search { get; init; }
}
