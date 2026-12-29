#nullable enable
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Entities;

/// <summary>A photo or a video, with an optional caption.</summary>
public record EntryItemContent(MediaFile? Photo, VideoLink? Video, string? Caption);

/// <summary>One photo or video in an entry, shown in <see cref="Position"/> order.</summary>
public class EntryItem
{
    public const int CaptionMaxLength = 300;

    public Guid Id { get; private set; }
    public Guid EntryId { get; private set; }
    public int Position { get; private set; }
    public Guid? PhotoId { get; private set; }
    public MediaFile? Photo { get; private set; }
    public VideoLink? Video { get; private set; }
    public string? Caption { get; private set; }

    private EntryItem() { }

    internal EntryItem(Guid entryId, int position, EntryItemContent content)
    {
        if (content.Photo is null == content.Video is null)
            throw new DomainException("Each item needs either a photo or a video");

        Id = Guid.CreateVersion7();
        EntryId = entryId;
        Position = position;
        Photo = content.Photo;
        PhotoId = content.Photo?.Id;
        Video = content.Video;
        Caption = content.Caption?.Trim();
    }
}
