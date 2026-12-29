using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HBlog.Infrastructure.Data;

internal class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("Entries");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Title).HasMaxLength(Entry.TitleMaxLength);
        builder.Property(e => e.Excerpt).HasMaxLength(Entry.ExcerptMaxLength);
        builder.Property(e => e.Slug).HasConversion(s => s.Value, v => Slug.FromValue(v)).HasMaxLength(Slug.MaxLength);
        builder.HasIndex(e => new { e.SiteId, e.Type, e.Slug }).IsUnique();
        builder.HasIndex(e => new { e.SiteId, e.Status, e.PublishedAt });

        builder.HasOne<Site>().WithMany().HasForeignKey(e => e.SiteId);
        builder.HasOne(e => e.Author).WithMany().HasForeignKey(e => e.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Items).WithOne().HasForeignKey(i => i.EntryId);
        builder.HasMany(e => e.Tags).WithMany(t => t.Entries).UsingEntity("EntryTags");
    }
}

internal class EntryItemConfiguration : IEntityTypeConfiguration<EntryItem>
{
    public void Configure(EntityTypeBuilder<EntryItem> builder)
    {
        builder.ToTable("EntryItems", t => t.HasCheckConstraint(
            "CK_EntryItems_PhotoOrVideo", "(\"PhotoId\" IS NULL) <> (\"VideoUrl\" IS NULL)"));
        builder.HasOne(i => i.Photo).WithMany().HasForeignKey(i => i.PhotoId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Video).HasConversion(v => v!.Url, v => VideoLink.Parse(v)).HasColumnName("VideoUrl").HasMaxLength(200);
        builder.Property(i => i.Caption).HasMaxLength(EntryItem.CaptionMaxLength);
    }
}

internal class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("Tags");
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Name).HasMaxLength(Tag.NameMaxLength);
        builder.Property(t => t.Slug).HasConversion(s => s.Value, v => Slug.FromValue(v)).HasMaxLength(Slug.MaxLength);
        builder.HasIndex(t => new { t.SiteId, t.Slug }).IsUnique();
        builder.HasOne<Site>().WithMany().HasForeignKey(t => t.SiteId);
    }
}
