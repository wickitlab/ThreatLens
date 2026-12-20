using Microsoft.EntityFrameworkCore;

namespace ThreatLens.Data;

/// Startup migrations that every service can run at the same time.
public static class DatabaseMigrations
{
    /// "ThreatLn" in ASCII. Any fixed number works, as long as every service
    /// uses the same one.
    private const long MigrationLockKey = 0x5468726561744C6E;

    /// Applies pending migrations, one service at a time. Every service
    /// migrates on startup and under Aspire they all start together, so on a
    /// fresh database two of them would apply the same migration and the slower
    /// one would crash ("relation ... already exists"). A Postgres advisory
    /// lock, held on one open connection while the migrations run, makes the
    /// others wait; they then find nothing left to apply.
    public static async Task MigrateOneAtATimeAsync(this ThreatLensDbContext db, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_lock({MigrationLockKey})", ct);
            try
            {
                await db.Database.MigrateAsync(ct);
            }
            finally
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({MigrationLockKey})", CancellationToken.None);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
