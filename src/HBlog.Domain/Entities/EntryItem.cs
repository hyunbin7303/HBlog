#nullable enable
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Entities;

/// <summary>One piece of media in an entry, shown in <see cref="Position"/> order.</summary>
public class EntryItem
{
    public const int CaptionMaxLength = 300;

    public Guid Id { get; private set; }
    public Guid EntryId { get; private set; }
    public int Position { get; private set; }
    public VideoLink Video { get; private set; } = null!;
    public string? Caption { get; private set; }

    private EntryItem() { }

    internal EntryItem(Guid entryId, int position, VideoLink video, string? caption)
    {
        Id = Guid.CreateVersion7();
        EntryId = entryId;
        Position = position;
        Video = video;
        Caption = caption;
    }
}
