namespace HBlog.Application.Media;

/// <summary>Public file storage, such as Cloudflare R2.</summary>
public interface IMediaStorage
{
    /// <summary>False when the server has no storage settings.</summary>
    bool IsConfigured { get; }

    string GetUrl(string key);
    Task PutAsync(string key, byte[] content, string contentType, CancellationToken ct);

    /// <summary>Deletes files. Problems are logged, not thrown: a leftover file harms nobody.</summary>
    Task DeleteAsync(IReadOnlyCollection<string> keys);
}
