#nullable enable
using System.Security.Cryptography;
using System.Text;
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.Entities;

/// <summary>
/// Lets one person create an account. Only a hash of its token is stored, so the link
/// cannot be read back from the database.
/// </summary>
public class Invite : BaseEntity<Guid>
{
    public const int NameMaxLength = 100;
    public const int MaxOpenPerSite = 20;
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    /// <summary>The site whose owner sent it.</summary>
    public Guid SiteId { get; private set; }
    /// <summary>Role on that site, or null for someone who will start a site of their own.</summary>
    public SiteRole? Role { get; private set; }
    /// <summary>Who it is for, to recognise it in the list.</summary>
    public string Name { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private Invite() { }

    public static (Invite Invite, string Token) Create(Guid siteId, string name, SiteRole? role)
    {
        name = name.Trim();
        if (name.Length is 0 or > NameMaxLength)
            throw new DomainException($"Name must be between 1 and {NameMaxLength} characters");
        if (role is { } r && !Enum.IsDefined(r))
            throw new DomainException("Unknown site role");

        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        var now = DateTime.UtcNow;
        return (new Invite
        {
            Id = Guid.CreateVersion7(),
            SiteId = siteId,
            Role = role,
            Name = name,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
        }, token);
    }

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
