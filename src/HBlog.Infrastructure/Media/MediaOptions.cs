namespace HBlog.Infrastructure.Media;

/// <summary>Settings for an S3-compatible bucket whose files are publicly readable.</summary>
public class MediaOptions
{
    public const string SectionName = "Media";

    /// <summary>For R2: https://ACCOUNT_ID.r2.cloudflarestorage.com</summary>
    public string ServiceUrl { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;

    /// <summary>Address visitors load photos from, such as https://media.example.com</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>Creates the bucket on first upload. For local development only.</summary>
    public bool CreateBucket { get; set; }

    public bool IsComplete => !new[] { ServiceUrl, AccessKey, SecretKey, Bucket, PublicBaseUrl }.Any(string.IsNullOrWhiteSpace);
}
