using System.Net;
using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.IntegrationTests.Entries;
using ImageMagick;
using Microsoft.AspNetCore.Hosting;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Media;

public class MediaTests
{
    private static readonly HttpClient Visitor = new();
    private EntryClient _site = null!;

    [SetUp]
    public async Task SetUp() => _site = await EntryClient.StartAsync();

    private async Task<MediaDto> UploadAsync(byte[] photo, string name)
    {
        var response = await _site.TryUploadAsync(photo, name);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<MediaDto>())!;
    }

    [TestCase("phone.jpg")]
    [TestCase("phone.heic")]
    public async Task Phone_photo_is_upright_true_to_colour_and_private(string name)
    {
        var original = Photos.Fixture(name);
        using (var source = new MagickImage(original))
        {
            Assert.That(source.GetExifProfile()?.GetValue(ExifTag.GPSLatitude), Is.Not.Null, "fixture has a location");
            Assert.That(source.GetColorProfile(), Is.Not.Null, "fixture has a colour profile");
        }

        var media = await UploadAsync(original, name);

        Assert.That((media.Width, media.Height), Is.EqualTo((480, 640)));
        Assert.That(media.Sizes.Select(s => (s.Width, s.Height)), Is.EqualTo(new[] { (360, 480), (480, 640) }));
        foreach (var size in media.Sizes)
        {
            var response = await Visitor.GetAsync(size.Url);
            Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("image/webp"));
            Assert.That(response.Headers.CacheControl!.MaxAge, Is.EqualTo(TimeSpan.FromDays(365)));

            using var image = new MagickImage(await response.Content.ReadAsByteArrayAsync());
            Assert.That((image.Width, image.Height), Is.EqualTo(((uint)size.Width, (uint)size.Height)));
            Assert.That(image.ProfileNames, Is.Empty, "no location, camera or colour data left");
            using var pixels = image.GetPixels();
            var top = pixels.GetPixel(image.ToMiddle(), 20).ToColor()!;
            var bottom = pixels.GetPixel(image.ToMiddle(), (int)image.Height - 20).ToColor()!;
            Assert.That(top.R, Is.GreaterThan(180).And.GreaterThan(top.B * 2), "red on top");
            Assert.That(bottom.B, Is.GreaterThan(180).And.GreaterThan(bottom.R * 2), "blue below");
        }
    }

    [Test]
    public async Task Large_photo_gets_three_sizes_and_small_ones_are_never_enlarged()
    {
        var large = await UploadAsync(Photos.Jpeg(4000, 3000), "large.jpg");
        var small = await UploadAsync(Photos.Make(100, 50, MagickFormat.Png), "small.png");
        var smallJpeg = await UploadAsync(Photos.Jpeg(100, 50), "small.jpg");
        var webp = await UploadAsync(Photos.Make(1200, 600, MagickFormat.WebP), "exact.webp");

        Assert.That(large.Sizes.Select(s => (s.Width, s.Height)), Is.EqualTo(new[] { (480, 360), (1200, 900), (2400, 1800) }));
        Assert.That(small.Sizes.Select(s => (s.Width, s.Height)), Is.EqualTo(new[] { (100, 50) }));
        Assert.That(smallJpeg.Sizes.Select(s => (s.Width, s.Height)), Is.EqualTo(new[] { (100, 50) }));
        Assert.That(webp.Sizes.Select(s => (s.Width, s.Height)), Is.EqualTo(new[] { (480, 240), (1200, 600) }));
    }

    private static IEnumerable<TestCaseData> BadFiles()
    {
        yield return new TestCaseData("<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray()).SetArgDisplayNames("svg");
        yield return new TestCaseData("push graphic-context\nimage over 0,0 0,0 'https://example.com/'"u8.ToArray()).SetArgDisplayNames("script");
        yield return new TestCaseData(Photos.Make(10, 10, MagickFormat.Gif)).SetArgDisplayNames("gif");
        yield return new TestCaseData(Array.Empty<byte>()).SetArgDisplayNames("empty");
        yield return new TestCaseData((byte[])[0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3]).SetArgDisplayNames("broken jpeg");
        yield return new TestCaseData(Photos.Make(9000, 7000, MagickFormat.Png)).SetArgDisplayNames("too many pixels");
        yield return new TestCaseData(new byte[25 * 1024 * 1024 + 1]).SetArgDisplayNames("too large");
    }

    [TestCaseSource(nameof(BadFiles))]
    public async Task Unsuitable_files_are_rejected(byte[] file)
    {
        var response = await _site.TryUploadAsync(file, "photo.jpg");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _site.Http.GetFromJsonAsync<PagedDto<MediaDto>>(_site.Media))!.Total, Is.Zero);
    }

    [Test]
    public async Task Gallery_mixes_photos_and_videos_in_order()
    {
        var (first, second) = (await _site.UploadAsync("beach"), await _site.UploadAsync());
        var entry = await _site.CreateAsync("Trip", body: null, type: EntryType.Gallery,
            items: [new(VideoUrl: EntryClient.Video), new(second.Id, Caption: "b"), new(first.Id, Caption: "a")]);

        await _site.UpdateAsync(entry.Id, new EntrySaveDto { Title = "Trip", Items = [new(first.Id, Caption: "a"), new(VideoUrl: EntryClient.Video), new(second.Id, Caption: "b")] });
        await _site.PublishAsync(entry.Id);
        var saved = (await _site.Http.GetFromJsonAsync<EntryDto>($"{_site.Entries}/{entry.Id}"))!;

        Assert.That(saved.Items.Select(i => (i.Photo?.Id, i.Video?.Provider, i.Caption)),
            Is.EqualTo(new[] { ((Guid?)first.Id, (string?)null, "a"), (null, "YouTube", null), (second.Id, null, "b") }));
        Assert.That(saved.Items[0].Photo!.Alt, Is.EqualTo("beach"));
        Assert.That((await _site.ListAsync()).Items.Single().Cover!.Id, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task Item_with_both_photo_and_video_is_rejected()
    {
        var photo = await _site.UploadAsync();

        var response = await _site.PostAsync(new EntryCreateDto { Type = EntryType.Post, Title = "Both", Items = [new(photo.Id, EntryClient.Video)] });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Photo_in_use_is_kept_and_unused_photo_is_deleted_with_its_files()
    {
        var (listed, inText, unused) = (await _site.UploadAsync(), await _site.UploadAsync(), await _site.UploadAsync());
        await _site.CreateAsync("Album", type: EntryType.Gallery, items: [new(listed.Id)]);
        await _site.CreateAsync("Story", body: $"Look: ![]({inText.Url})");

        async Task<HttpResponseMessage> Delete(MediaDto photo) => await _site.Http.DeleteAsync($"{_site.Media}/{photo.Id}");

        var refused = await Delete(listed);
        Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await refused.Content.ReadAsStringAsync(), Does.Contain("Album"));
        Assert.That((await Delete(inText)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await Delete(unused)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That((await Visitor.GetAsync(unused.Url)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Visitor.GetAsync(listed.Url)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _site.Http.GetFromJsonAsync<PagedDto<MediaDto>>(_site.Media))!.Items.Select(m => m.Id), Is.EqualTo(new[] { inText.Id, listed.Id }));
    }

    [Test]
    public async Task Alt_text_can_be_changed()
    {
        var photo = await _site.UploadAsync("before");

        var response = await _site.Http.PutAsJsonAsync($"{_site.Media}/{photo.Id}", new MediaUpdateDto("after"));

        Assert.That((await response.Content.ReadFromJsonAsync<MediaDto>())!.Alt, Is.EqualTo("after"));
        Assert.That((await _site.Http.GetFromJsonAsync<PagedDto<MediaDto>>(_site.Media))!.Items.Single().Alt, Is.EqualTo("after"));
    }

    [Test]
    public async Task Without_storage_settings_uploads_explain_the_problem()
    {
        await using var api = ApiFixture.Api.WithWebHostBuilder(b => b.UseSetting("Media:Bucket", ""));
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = _site.Http.DefaultRequestHeaders.Authorization;

        var form = new MultipartFormDataContent { { new ByteArrayContent(Photos.Jpeg(8, 8)), "File", "x.jpg" } };
        var response = await client.PostAsync(_site.Media, form);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }
}

file static class ImageExtensions
{
    public static int ToMiddle(this MagickImage image) => (int)image.Width / 2;
}
