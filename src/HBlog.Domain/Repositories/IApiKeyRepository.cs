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
    /// <summary>Looks up a key a frontend sent and notes that it was used.</summary>
    Task<ApiKeyAccess?> UseAsync(string value, CancellationToken ct);
}
