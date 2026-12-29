using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;
using NUnit.Framework;

namespace HBlog.UnitTests.Domain;

public class VideoLinkTests
{
    private const string YouTubeUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

    [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/watch?app=desktop&v=dQw4w9WgXcQ&t=42s")]
    [TestCase("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [TestCase("youtu.be/dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/live/dQw4w9WgXcQ?feature=share")]
    [TestCase("  https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ  ")]
    public void YouTube_links_become_one_address(string input)
    {
        var video = VideoLink.Parse(input);

        Assert.That(video.Url, Is.EqualTo(YouTubeUrl));
        Assert.That(video.EmbedUrl, Is.EqualTo("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ"));
    }

    [TestCase("https://vimeo.com/76979871", "https://vimeo.com/76979871", "https://player.vimeo.com/video/76979871")]
    [TestCase("https://vimeo.com/76979871/abc123def4?share=copy", "https://vimeo.com/76979871/abc123def4", "https://player.vimeo.com/video/76979871?h=abc123def4")]
    [TestCase("https://player.vimeo.com/video/76979871?h=abc123def4&title=0", "https://vimeo.com/76979871/abc123def4", "https://player.vimeo.com/video/76979871?h=abc123def4")]
    [TestCase("https://player.vimeo.com/video/76979871?title=0", "https://vimeo.com/76979871", "https://player.vimeo.com/video/76979871")]
    public void Vimeo_links_keep_the_privacy_hash(string input, string url, string embedUrl)
    {
        var video = VideoLink.Parse(input);

        Assert.That((video.Url, video.EmbedUrl), Is.EqualTo((url, embedUrl)));
        Assert.That(VideoLink.Parse(video.Url), Is.EqualTo(video));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("https://example.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://evil.com/https://youtu.be/dQw4w9WgXcQ")]
    [TestCase("https://youtube.com.evil.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("javascript:alert(1)//youtu.be/dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ\"><script>")]
    [TestCase("https://www.youtube.com/playlist?list=PL123")]
    [TestCase("https://www.youtube.com/@somechannel")]
    [TestCase("https://vimeo.com/channels/staffpicks")]
    public void Other_links_are_rejected(string input)
        => Assert.Throws<DomainException>(() => VideoLink.Parse(input));
}
