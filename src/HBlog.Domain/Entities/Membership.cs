namespace HBlog.Domain.Entities;

public class Membership
{
    public Guid SiteId { get; private set; }
    public Guid UserId { get; private set; }
    public SiteRole Role { get; internal set; }
    public DateTime CreatedAt { get; private set; }

    public Site Site { get; private set; }
    public User User { get; private set; }

    private Membership() { }

    internal Membership(Guid siteId, Guid userId, SiteRole role)
    {
        SiteId = siteId;
        UserId = userId;
        Role = role;
        CreatedAt = DateTime.UtcNow;
    }
}
