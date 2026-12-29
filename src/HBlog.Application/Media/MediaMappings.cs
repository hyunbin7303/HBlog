using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;

namespace HBlog.Application.Media;

public static class MediaMappings
{
    public static MediaDto ToDto(this MediaFile media, IMediaStorage storage)
    {
        var sizes = media.Sizes.Select(s => new MediaSizeDto(storage.GetUrl(media.KeyFor(s)), s.Width, s.Height)).ToList();
        var largest = sizes[^1];
        return new MediaDto(media.Id, media.FileName, media.Alt, largest.Url, largest.Width, largest.Height, sizes, media.CreatedAt);
    }
}
