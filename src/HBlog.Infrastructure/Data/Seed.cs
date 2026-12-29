using System.Text.Json;
using HBlog.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HBlog.Infrastructure.Data
{
    public static class Seed
    {
        private static readonly string[] Roles = ["Member", "Admin", "Moderator"];

        /// <summary>
        /// Applies migrations and required data. Failures stop startup, because the API
        /// cannot work against a database that is missing tables.
        /// </summary>
        public static async Task SeedDataAsync(IServiceProvider services, bool isProd)
        {
            var context = services.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();

            await SeedRolesAsync(services.GetRequiredService<RoleManager<AppRole>>());
            if (!isProd)
            {
                await SeedUsersAsync(services.GetRequiredService<UserManager<User>>());
                await SeedAdminAsync(services.GetRequiredService<UserManager<User>>());
            }
        }

        private static async Task SeedRolesAsync(RoleManager<AppRole> roleManager)
        {
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    EnsureSucceeded(await roleManager.CreateAsync(new AppRole { Name = role }));
            }
        }

        private static async Task SeedUsersAsync(UserManager<User> userManager)
        {
            if (await userManager.Users.AnyAsync()) return;

            var path = Path.Combine(AppContext.BaseDirectory, "Data", "UserSeedData.json");
            var users = JsonSerializer.Deserialize<List<User>>(await File.ReadAllTextAsync(path))!;
            foreach (var user in users)
            {
                user.UserName = user.UserName!.ToLower();
                EnsureSucceeded(await userManager.CreateAsync(user, "Testing#1234!"));
                EnsureSucceeded(await userManager.AddToRoleAsync(user, "Member"));
            }
        }

        /// <summary>Makes the first sample user the administrator, so that part can be tried out too.</summary>
        private static async Task SeedAdminAsync(UserManager<User> userManager)
        {
            if ((await userManager.GetUsersInRoleAsync("Admin")).Count > 0) return;
            if (await userManager.FindByNameAsync("hyunbin7303") is { } user)
                EnsureSucceeded(await userManager.AddToRoleAsync(user, "Admin"));
        }

        private static void EnsureSucceeded(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException("Seeding failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
