#nullable enable
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;

namespace HBlog.Domain.Entities;

public class Tag : BaseEntity<Guid>
{
    public const int NameMaxLength = 50;

    public Guid SiteId { get; private set; }
    public string Name { get; private set; } = null!;
    public Slug Slug { get; private set; } = null!;
    public ICollection<Entry> Entries { get; private set; } = [];

    private Tag() { }

    public static Tag Create(Guid siteId, string name)
    {
        name = name.Trim().TrimStart('#').Trim();
        if (name.Length is 0 or > NameMaxLength)
            throw new DomainException($"Tag must be between 1 and {NameMaxLength} characters");

        return new Tag
        {
            Id = Guid.CreateVersion7(),
            SiteId = siteId,
            Name = name,
            // Keeps C, C# and C++ apart.
            Slug = Slug.FromString(name.Replace("#", "sharp").Replace("+", "plus")),
        };
    }
}
