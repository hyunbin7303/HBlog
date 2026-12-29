#nullable enable
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Entities;

/// <summary>What the author can edit. Saving replaces all of it.</summary>
public record EntryContent(
    string Title,
    string? Excerpt,
    string? Body,
    IReadOnlyList<EntryItemContent> Items,
    IReadOnlyList<Tag> Tags);

/// <summary>A blog post or gallery on one site.</summary>
public class Entry : BaseEntity<Guid>
{
    public const int TitleMaxLength = 200;
    public const int ExcerptMaxLength = 500;
    public const int BodyMaxLength = 200_000;
    public const int MaxItems = 200;
    public const int MaxTags = 20;

    private readonly List<EntryItem> _items = [];
    private readonly List<Tag> _tags = [];

    public Guid SiteId { get; private set; }
    public Guid AuthorId { get; private set; }
    public User Author { get; private set; } = null!;
    public EntryType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public Slug Slug { get; private set; } = null!;
    public string Excerpt { get; private set; } = string.Empty;

    /// <summary>Markdown.</summary>
    public string Body { get; private set; } = string.Empty;
    public EntryStatus Status { get; private set; } = EntryStatus.Draft;

    /// <summary>When it was first published. Kept while unpublished, so republishing does not reorder a blog.</summary>
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<EntryItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<Tag> Tags => _tags.AsReadOnly();

    private Entry() { }

    public static Entry Create(Guid siteId, Guid authorId, EntryType type, Slug slug, EntryContent content)
    {
        if (!Enum.IsDefined(type))
            throw new DomainException("Unknown entry type");

        var entry = new Entry
        {
            Id = Guid.CreateVersion7(),
            SiteId = siteId,
            AuthorId = authorId,
            Type = type,
            CreatedAt = DateTime.UtcNow,
        };
        entry.Update(slug, content);
        return entry;
    }

    public void Update(Slug slug, EntryContent content)
    {
        var title = content.Title.Trim();
        EnsureLength("Title", title, 1, TitleMaxLength);
        EnsureLength("Excerpt", content.Excerpt, 0, ExcerptMaxLength);
        EnsureLength("Body", content.Body, 0, BodyMaxLength);
        if (content.Items.Count > MaxItems)
            throw new DomainException($"An entry can hold up to {MaxItems} items");
        if (content.Tags.Count > MaxTags)
            throw new DomainException($"An entry can have up to {MaxTags} tags");
        if (content.Tags.Any(t => t.SiteId != SiteId))
            throw new DomainException("Tags must belong to the same site as the entry");
        if (content.Items.Any(i => i.Photo is not null && i.Photo.SiteId != SiteId))
            throw new DomainException("Photos must belong to the same site as the entry");
        foreach (var item in content.Items)
            EnsureLength("Caption", item.Caption, 0, EntryItem.CaptionMaxLength);

        Title = title;
        Slug = slug;
        Excerpt = content.Excerpt?.Trim() ?? string.Empty;
        Body = content.Body ?? string.Empty;

        _items.Clear();
        _items.AddRange(content.Items.Select((item, i) => new EntryItem(Id, i, item)));

        _tags.RemoveAll(t => !content.Tags.Contains(t));
        _tags.AddRange(content.Tags.Except(_tags).ToList());

        if (Status == EntryStatus.Published) EnsurePublishable();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Publish()
    {
        if (Status == EntryStatus.Published) return;

        EnsurePublishable();
        Status = EntryStatus.Published;
        UpdatedAt = DateTime.UtcNow;
        PublishedAt ??= UpdatedAt;
    }

    public void Unpublish()
    {
        if (Status == EntryStatus.Draft) return;

        Status = EntryStatus.Draft;
        UpdatedAt = DateTime.UtcNow;
    }

    private void EnsurePublishable()
    {
        if (Type == EntryType.Gallery && _items.Count == 0)
            throw new DomainException("A published gallery needs at least one photo or video");
        if (Type == EntryType.Post && _items.Count == 0 && string.IsNullOrWhiteSpace(Body))
            throw new DomainException("A published post needs some text, a photo or a video");
    }

    private static void EnsureLength(string field, string? value, int min, int max)
    {
        var length = value?.Length ?? 0;
        if (length < min) throw new DomainException($"{field} is required");
        if (length > max) throw new DomainException($"{field} can be up to {max} characters");
    }
}
