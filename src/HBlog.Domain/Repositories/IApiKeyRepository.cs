#nullable enable
using HBlog.Domain.Entities;

namespace HBlog.Domain.Repositories;

/// <summary>What a key gives access to.</summary>
public record ApiKeyAccess(Guid SiteId, List<string> AllowedOrigins);

public interface IApiKeyRepository
{
    Task<List<ApiKey>> ListAsync(Guid siteId, CancellationToken ct);
    Task AddAsync(ApiKey key, CancellationToken ct);
    /// <returns>False when the site has no such key.</returns>
    Task<bool> RemoveAsync(Guid siteId, Guid keyId, CancellationToken ct);
    /// <summary>Looks up a key that was sent with a request.</summary>
    /// <param name="countAsUse">Whether to remember that the key was used.</param>
    Task<ApiKeyAccess?> UseAsync(string value, bool countAsUse, CancellationToken ct);
}
