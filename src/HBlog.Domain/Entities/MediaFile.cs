#nullable enable
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.Entities;

/// <summary>One stored version of a photo.</summary>
public record MediaSize(int Width, int Height);

/// <summary>A photo in a site's library, stored as several WebP versions.</summary>
public class MediaFile : BaseEntity<Guid>
{
    public const int AltMaxLength = 300;
    public const int FileNameMaxLength = 200;

    private readonly List<MediaSize> _sizes = [];

    public Guid SiteId { get; private set; }
    public string FileName { get; private set; } = null!;

    /// <summary>Describes the photo for people who cannot see it.</summary>
    public string Alt { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    /// <summary>Smallest first.</summary>
    public IReadOnlyList<MediaSize> Sizes => _sizes.AsReadOnly();

    private MediaFile() { }

    public static MediaFile Create(Guid siteId, string fileName, string? alt, IEnumerable<MediaSize> sizes)
    {
        fileName = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        var media = new MediaFile
        {
            Id = Guid.CreateVersion7(),
            SiteId = siteId,
            FileName = fileName.Length switch
            {
                0 => "photo",
                > FileNameMaxLength => fileName[..FileNameMaxLength],
                _ => fileName,
            },
            CreatedAt = DateTime.UtcNow,
        };
        media._sizes.AddRange(sizes.OrderBy(s => s.Width));
        media.SetAlt(alt);
        return media;
    }

    public void SetAlt(string? alt)
    {
        alt = alt?.Trim() ?? string.Empty;
        if (alt.Length > AltMaxLength)
            throw new DomainException($"Alt text can be up to {AltMaxLength} characters");
        Alt = alt;
    }

    /// <summary>Where a version is kept in storage. Never changes, so browsers can cache it forever.</summary>
    public string KeyFor(MediaSize size) => $"sites/{SiteId}/{Id}/{size.Width}.webp";
}
