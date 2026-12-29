using ImageMagick;
using NUnit.Framework;

namespace HBlog.IntegrationTests.Media;

internal static class Photos
{
    public static byte[] Jpeg(uint width, uint height) => Make(width, height, MagickFormat.Jpeg);

    public static byte[] Make(uint width, uint height, MagickFormat format)
    {
        using var image = new MagickImage(MagickColors.Teal, width, height);
        return image.ToByteArray(format);
    }

    /// <summary>
    /// phone.jpg and phone.heic imitate a phone photo: stored sideways with a rotation flag
    /// (red ends up on top, blue below), in Display P3 colours, with a GPS position.
    /// </summary>
    public static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", name));
}
