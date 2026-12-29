using HBlog.Application.Media;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.Entities;
using ImageMagick;

namespace HBlog.Infrastructure.Media;

public sealed class ImageProcessor : IImageProcessor
{
    // Longest side of each version: thumbnail, article width, full screen.
    private static readonly uint[] Edges = [480, 1200, 2400];
    private const long MaxPixels = 60_000_000;
    private const uint Quality = 82;

    // Phone photos take a lot of memory once unpacked, so handle one at a time.
    private static readonly SemaphoreSlim Gate = new(1);

    // Pixels beyond this go to a temporary file, so a 48-megapixel photo fits on a 512 MB server.
    static ImageProcessor() => ResourceLimits.Memory = 64 * 1024 * 1024;

    public async Task<IReadOnlyList<ProcessedImage>> ProcessAsync(byte[] upload, CancellationToken ct)
    {
        // The format comes from the content, never the file name, and only these decoders
        // ever run: ImageMagick also reads formats that can fetch files or run scripts.
        var format = DetectFormat(upload) ?? throw new DomainException("Upload a JPEG, PNG, WebP or HEIC photo");

        await Gate.WaitAsync(ct);
        try
        {
            return await Task.Run(() => Process(upload, format, ct), ct);
        }
        catch (MagickException ex)
        {
            throw new DomainException("This photo could not be read. It may be damaged", ex);
        }
        finally
        {
            Gate.Release();
        }
    }

    private static List<ProcessedImage> Process(byte[] upload, MagickFormat format, CancellationToken ct)
    {
        var info = new MagickImageInfo(upload, new MagickReadSettings { Format = format });
        if ((long)info.Width * info.Height > MaxPixels)
            throw new DomainException($"Photos can have up to {MaxPixels / 1_000_000} megapixels");

        var settings = new MagickReadSettings { Format = format };
        // Lets the JPEG decoder shrink while reading, which saves most of the memory.
        // Only for large photos, because the same hint makes it enlarge small ones.
        if (Math.Max(info.Width, info.Height) > Edges[^1])
            settings.SetDefine(MagickFormat.Jpeg, "size", $"{Edges[^1]}x{Edges[^1]}");

        using var image = new MagickImage(upload, settings);
        // Shrink first: every later step then works on a small copy.
        if (Math.Max(image.Width, image.Height) > Edges[^1])
            image.Resize(new MagickGeometry(Edges[^1], Edges[^1]));
        image.AutoOrient();
        // Convert colours before dropping the profile, or iPhone photos turn dull.
        if (!image.TransformColorSpace(ColorProfiles.SRGB))
            image.ColorSpace = ColorSpace.sRGB;
        image.Strip();
        image.Quality = Quality;

        var results = new List<ProcessedImage>();
        foreach (var edge in Edges.Reverse())
        {
            ct.ThrowIfCancellationRequested();
            var longest = Math.Max(image.Width, image.Height);

            // Never enlarge. A photo smaller than every step is still stored once.
            if (longest < edge && edge != NextStepUp(longest)) continue;
            if (longest > edge) image.Resize(new MagickGeometry(edge, edge));
            if (results.Count > 0 && results[^1].Size.Width == image.Width) continue;

            results.Add(new ProcessedImage(new MediaSize((int)image.Width, (int)image.Height), image.ToByteArray(MagickFormat.WebP)));
        }
        return results;
    }

    private static uint NextStepUp(uint longest) => Edges.First(e => e >= longest);

    private static MagickFormat? DetectFormat(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return MagickFormat.Jpeg;
        if (data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return MagickFormat.Png;
        if (data.Length < 12) return null;
        if (data.StartsWith("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8)) return MagickFormat.WebP;
        if (!data[4..8].SequenceEqual("ftyp"u8)) return null;

        var brand = data[8..12];
        return brand.SequenceEqual("heic"u8) || brand.SequenceEqual("heix"u8) || brand.SequenceEqual("mif1"u8) || brand.SequenceEqual("msf1"u8)
            ? MagickFormat.Heic
            : null;
    }
}
