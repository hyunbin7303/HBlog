using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HBlog.Infrastructure.Data;

internal class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("Sites");
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Name).HasMaxLength(Site.NameMaxLength);
        builder.Property(s => s.Slug)
            .HasConversion(s => s.Value, v => Slug.FromValue(v))
            .HasMaxLength(200);
        builder.HasIndex(s => s.Slug).IsUnique();
    }
}

internal class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("Memberships");
        builder.HasKey(m => new { m.SiteId, m.UserId });
        builder.HasIndex(m => m.UserId);
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(m => m.Site).WithMany(s => s.Memberships).HasForeignKey(m => m.SiteId);
        builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);

        // Accounts are soft-deleted and their tokens stay valid until they expire,
        // so a deleted user must stop counting as a member everywhere.
        builder.HasQueryFilter(m => !m.User.IsDeleted);
    }
}
