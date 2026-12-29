using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HBlog.Infrastructure.Data;

internal static class DbContextExtensions
{
    /// <returns>False when another record already uses the same unique value.</returns>
    public static async Task<bool> TrySaveChangesAsync(this DbContext context, CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
