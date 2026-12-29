using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using HBlog.Application.Media;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HBlog.Infrastructure.Media;

public sealed class S3MediaStorage(IOptions<MediaOptions> options, ILogger<S3MediaStorage> logger) : IMediaStorage, IDisposable
{
    private readonly MediaOptions _options = options.Value;
    private readonly Lazy<AmazonS3Client> _client = new(() => CreateClient(options.Value));
    private volatile bool _bucketReady = !options.Value.CreateBucket;

    public bool IsConfigured => _options.IsComplete;

    public string GetUrl(string key) => $"{_options.PublicBaseUrl.TrimEnd('/')}/{key}";

    public async Task PutAsync(string key, byte[] content, string contentType, CancellationToken ct)
    {
        await EnsureBucketAsync(ct);

        using var stream = new MemoryStream(content);
        var request = new PutObjectRequest
        {
            BucketName = _options.Bucket,
            Key = key,
            InputStream = stream,
            ContentType = contentType,
            // R2 does not support the SDK's default streaming signature.
            UseChunkEncoding = false,
        };
        request.Headers.CacheControl = "public, max-age=31536000, immutable";
        await _client.Value.PutObjectAsync(request, ct);
    }

    public async Task DeleteAsync(IReadOnlyCollection<string> keys)
    {
        foreach (var key in keys)
        {
            try
            {
                await _client.Value.DeleteObjectAsync(_options.Bucket, key);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not delete {Key} from media storage.", key);
            }
        }
    }

    private async Task EnsureBucketAsync(CancellationToken ct)
    {
        if (_bucketReady) return;
        try
        {
            await _client.Value.PutBucketAsync(_options.Bucket, ct);
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode is "BucketAlreadyOwnedByYou" or "BucketAlreadyExists")
        {
        }
        _bucketReady = true;
    }

    private static AmazonS3Client CreateClient(MediaOptions options) => new(
        new BasicAWSCredentials(options.AccessKey, options.SecretKey),
        new AmazonS3Config
        {
            ServiceURL = options.ServiceUrl,
            AuthenticationRegion = "auto",
            ForcePathStyle = true,
            // Newer SDKs add checksums that R2 does not accept.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        });

    public void Dispose()
    {
        if (_client.IsValueCreated) _client.Value.Dispose();
    }
}
