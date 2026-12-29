using HBlog.Domain.Entities;

namespace HBlog.Application.Media;

public record ProcessedImage(MediaSize Size, byte[] Content);

public interface IImageProcessor
{
    /// <summary>
    /// Turns an uploaded photo into upright WebP versions without hidden details such as
    /// where it was taken. Throws DomainException when it is not a supported photo.
    /// </summary>
    Task<IReadOnlyList<ProcessedImage>> ProcessAsync(byte[] upload, CancellationToken ct);
}
