using System.ComponentModel.DataAnnotations;
using HBlog.Domain.Entities;

namespace HBlog.Contract.DTOs;

public record MediaSizeDto(string Url, int Width, int Height);

/// <param name="Url">The largest version.</param>
/// <param name="Sizes">Every version, smallest first. Suits an img srcset.</param>
public record MediaDto(
    Guid Id, string FileName, string Alt, string Url, int Width, int Height,
    IReadOnlyList<MediaSizeDto> Sizes, DateTime CreatedAt);

public record MediaUpdateDto([StringLength(MediaFile.AltMaxLength)] string? Alt);

public record PageQuery
{
    /// <summary>Starts at 1, which is also the default.</summary>
    [Range(1, 100_000)]
    public int Page { get; init; } = 1;

    /// <summary>Up to 100. The default is 20.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
