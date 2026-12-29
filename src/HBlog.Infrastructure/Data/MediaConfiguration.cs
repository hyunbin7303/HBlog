using HBlog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HBlog.Infrastructure.Data;

internal class MediaConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("Media");
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.FileName).HasMaxLength(MediaFile.FileNameMaxLength);
        builder.Property(m => m.Alt).HasMaxLength(MediaFile.AltMaxLength);
        builder.HasIndex(m => new { m.SiteId, m.CreatedAt });
        builder.HasOne<Site>().WithMany().HasForeignKey(m => m.SiteId);
        builder.OwnsMany(m => m.Sizes, s => s.ToJson());
    }
}
