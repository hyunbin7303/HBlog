using System.ComponentModel.DataAnnotations;
using HBlog.Domain.Entities;

namespace HBlog.Contract.DTOs;

/// <summary>Saving replaces the whole entry: anything left out is cleared, except the slug.</summary>
public record EntrySaveDto
{
    [Required, StringLength(Entry.TitleMaxLength)]
    public required string Title { get; init; }

    /// <summary>Address of the entry. Made from the title when left out on create, and unchanged when left out on update.</summary>
    [StringLength(200)]
    public string? Slug { get; init; }

    [StringLength(Entry.ExcerptMaxLength)]
    public string? Excerpt { get; init; }

    /// <summary>Markdown.</summary>
    [StringLength(Entry.BodyMaxLength)]
    public string? Body { get; init; }

    /// <summary>Media in display order.</summary>
    public List<EntryItemSaveDto>? Items { get; init; }

    /// <summary>Tag names. New ones are created.</summary>
    public List<string>? Tags { get; init; }
}

public record EntryCreateDto : EntrySaveDto
{
    [Required]
    public EntryType? Type { get; init; }
}

/// <param name="VideoUrl">A YouTube or Vimeo link.</param>
public record EntryItemSaveDto([Required] string VideoUrl, [StringLength(EntryItem.CaptionMaxLength)] string? Caption = null);

public record EntryItemDto(string VideoUrl, string Provider, string EmbedUrl, string? Caption);

public record EntryTagDto(string Name, string Slug);

public record EntryDto(
    Guid Id, EntryType Type, string Title, string Slug, string Excerpt, string Body, EntryStatus Status,
    DateTime? PublishedAt, DateTime CreatedAt, DateTime UpdatedAt, string? AuthorName,
    IReadOnlyList<EntryItemDto> Items, IReadOnlyList<EntryTagDto> Tags);

public record EntrySummaryDto(
    Guid Id, EntryType Type, string Title, string Slug, string Excerpt, EntryStatus Status,
    DateTime? PublishedAt, DateTime CreatedAt, DateTime UpdatedAt, IReadOnlyList<EntryTagDto> Tags);

public record TagDto(Guid Id, string Name, string Slug, int EntryCount);

public record PagedDto<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record EntryListQuery
{
    public EntryType? Type { get; init; }
    public EntryStatus? Status { get; init; }

    /// <summary>Slug of a tag.</summary>
    public string? Tag { get; init; }

    /// <summary>Text to find in the title.</summary>
    [StringLength(100)]
    public string? Search { get; init; }

    [Range(1, 100_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
