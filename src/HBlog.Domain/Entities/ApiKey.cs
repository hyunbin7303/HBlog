#nullable enable
using System.Security.Cryptography;
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.Entities;

/// <summary>
/// Lets a frontend read one site's published content. Websites carry it in code anyone can
/// open, so it is not a secret: it is stored as it is and can be shown again.
/// </summary>
public class ApiKey : BaseEntity<Guid>
{
    public const int NameMaxLength = 50;
    public const int ValueMaxLength = 40;
    public const int MaxPerSite = 10;
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public Guid SiteId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Value { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    /// <summary>Accurate to about an hour.</summary>
    public DateTime? LastUsedAt { get; private set; }

    private ApiKey() { }

    public static ApiKey Create(Guid siteId, string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > NameMaxLength)
            throw new DomainException($"Key name must be between 1 and {NameMaxLength} characters");
        return new ApiKey
        {
            Id = Guid.CreateVersion7(),
            SiteId = siteId,
            Name = name,
            Value = "hb_" + RandomNumberGenerator.GetString(Alphabet, 32),
            CreatedAt = DateTime.UtcNow,
        };
    }
}
