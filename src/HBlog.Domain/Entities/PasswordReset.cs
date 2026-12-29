#nullable enable
using System.Security.Cryptography;

namespace HBlog.Domain.Entities;

/// <summary>Lets one person choose a new password. Only a hash of its token is stored.</summary>
public class PasswordReset
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CreatedById { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private PasswordReset() { }

    public static (PasswordReset Reset, string Token) Create(Guid userId, Guid createdById)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        var now = DateTime.UtcNow;
        return (new PasswordReset
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            CreatedById = createdById,
            TokenHash = Invite.Hash(token),
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
        }, token);
    }
}
