using HBlog.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HBlog.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<User, AppRole, Guid,
        IdentityUserClaim<Guid>, AppUserRole, IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>
    {
        public AppDbContext()
        {
        }
        
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Site> Sites { get; set; }
        public DbSet<Membership> Memberships { get; set; }
        public DbSet<Entry> Entries { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<MediaFile> Media { get; set; }
        public DbSet<ApiKey> ApiKeys { get; set; }
        public DbSet<Invite> Invites { get; set; }
        public DbSet<PasswordReset> PasswordResets { get; set; }

        // Dates are written in UTC but the columns do not record that. Marking them on read
        // makes the JSON end in "Z", so browsers do not treat them as local time.
        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
            => builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
            v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            modelBuilder.Entity<User>(b =>
            {
                b.HasMany(userRole => userRole.UserRoles)
                    .WithOne(user => user.User)
                    .HasForeignKey(userRole => userRole.UserId)
                    .IsRequired();
                b.ToTable("User");
            });

            modelBuilder.Entity<AppRole>(b =>
            {
                b.HasMany(userRole => userRole.UserRoles)
                    .WithOne(user => user.Role)
                    .HasForeignKey(userRole => userRole.RoleId)
                    .IsRequired();
                b.ToTable("Role");
            });
            
            modelBuilder.Entity<AppUserRole>().ToTable("UserRole");
            modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
            modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaim");
            modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
            modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        }
    }
}
