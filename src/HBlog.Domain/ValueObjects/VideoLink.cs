#nullable enable
using System.Text.RegularExpressions;
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.ValueObjects;

/// <summary>
/// A YouTube or Vimeo video. Only the parts we recognise are kept, so an embed address
/// can never point anywhere else.
/// </summary>
public sealed partial record VideoLink
{
    public const string YouTube = "YouTube";
    public const string Vimeo = "Vimeo";

    public string Provider { get; }
    public string VideoId { get; }

    /// <summary>Vimeo adds this to the address of unlisted videos; they do not play without it.</summary>
    public string? PrivacyHash { get; }

    private VideoLink(string provider, string videoId, string? privacyHash = null)
    {
        Provider = provider;
        VideoId = videoId;
        PrivacyHash = privacyHash;
    }

    public string Url => Provider == YouTube
        ? $"https://www.youtube.com/watch?v={VideoId}"
        : $"https://vimeo.com/{VideoId}{(PrivacyHash is null ? "" : "/" + PrivacyHash)}";

    public string EmbedUrl => Provider == YouTube
        ? $"https://www.youtube-nocookie.com/embed/{VideoId}"
        : $"https://player.vimeo.com/video/{VideoId}{(PrivacyHash is null ? "" : "?h=" + PrivacyHash)}";

    public static VideoLink Parse(string? input)
    {
        var url = input?.Trim() ?? string.Empty;

        var match = YouTubeRegex().Match(url);
        if (match.Success)
            return new VideoLink(YouTube, match.Groups["id"].Value);

        match = VimeoRegex().Match(url);
        if (match.Success)
            return new VideoLink(Vimeo, match.Groups["id"].Value, match.Groups["hash"].Success ? match.Groups["hash"].Value : null);

        throw new DomainException("Video must be a YouTube or Vimeo link to a single video");
    }

    [GeneratedRegex(@"\A(?:https?://)?(?:(?:www\.|m\.|music\.)?youtube(?:-nocookie)?\.com/(?:watch\?(?:[^#\s]*&)?v=|(?:shorts|embed|live)/)|youtu\.be/)(?<id>[A-Za-z0-9_-]{11})(?:[?&#/]\S*)?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YouTubeRegex();

    [GeneratedRegex(@"\A(?:https?://)?(?:www\.)?(?:vimeo\.com/(?<id>[0-9]{1,15})(?:/(?<hash>[a-z0-9]{1,40}))?/?(?:[?#]\S*)?|player\.vimeo\.com/video/(?<id>[0-9]{1,15})/?(?:\?(?:[^#\s]*&)?h=(?<hash>[a-z0-9]{1,40})(?:[&#]\S*)?|[?#]\S*)?)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VimeoRegex();
}
