#nullable enable
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Entities;

public class Site : BaseEntity<Guid>
{
    public const int NameMaxLength = 100;

    public const int MaxAllowedOrigins = 20;
    private readonly List<Membership> _memberships = [];

    public string Name { get; private set; } = null!;
    public Slug Slug { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    /// <summary>Websites that may read this site's content from a browser. Empty means any.</summary>
    public List<string> AllowedOrigins { get; private set; } = [];
    public IReadOnlyCollection<Membership> Memberships => _memberships.AsReadOnly();

    private Site() { }

    public static Site Create(string name, string slug, Guid ownerId)
    {
        var site = new Site { Id = Guid.CreateVersion7(), CreatedAt = DateTime.UtcNow };
        site.Update(name, slug);
        site.AddMember(ownerId, SiteRole.Owner);
        return site;
    }

    public void Update(string name, string slug)
    {
        name = name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > NameMaxLength)
            throw new DomainException($"Site name must be between 1 and {NameMaxLength} characters");

        // Site slugs identify a site in API addresses, so they stay plain ASCII.
        if (slug is null || !slug.All(char.IsAscii))
            throw new DomainException("Site slug may only contain a-z, 0-9 and hyphens");

        Slug = Slug.FromValue(slug);
        Name = name;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAllowedOrigins(IEnumerable<string> addresses)
    {
        var origins = addresses.Where(a => !string.IsNullOrWhiteSpace(a)).Select(WebOrigin.Parse).Distinct().ToList();
        if (origins.Count > MaxAllowedOrigins)
            throw new DomainException($"A site can list up to {MaxAllowedOrigins} websites");
        AllowedOrigins = origins;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddMember(Guid userId, SiteRole role)
    {
        EnsureValid(role);
        if (_memberships.Any(m => m.UserId == userId))
            throw new DomainException("User is already a member of this site");

        _memberships.Add(new Membership(Id, userId, role));
    }

    /// <returns>False when the user is not a member.</returns>
    public bool ChangeRole(Guid userId, SiteRole role)
    {
        EnsureValid(role);
        var member = _memberships.Find(m => m.UserId == userId);
        if (member is null) return false;

        if (role != SiteRole.Owner) EnsureNotLastOwner(member);
        member.Role = role;
        return true;
    }

    /// <returns>False when the user is not a member.</returns>
    public bool RemoveMember(Guid userId)
    {
        var member = _memberships.Find(m => m.UserId == userId);
        if (member is null) return false;

        EnsureNotLastOwner(member);
        return _memberships.Remove(member);
    }

    private void EnsureNotLastOwner(Membership member)
    {
        if (member.Role == SiteRole.Owner && _memberships.Count(m => m.Role == SiteRole.Owner) == 1)
            throw new DomainException("A site must keep at least one owner");
    }

    private static void EnsureValid(SiteRole role)
    {
        if (!Enum.IsDefined(role))
            throw new DomainException("Unknown site role");
    }
}
