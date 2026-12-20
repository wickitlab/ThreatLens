using Microsoft.EntityFrameworkCore;
using ThreatLens.Data;
using ThreatLens.Domain;

namespace ThreatLens.Ingest.Api;

public static class IngestAuth
{
    public const string InitialKeyName = "initial-bootstrap";

    /// Applies pending migrations and, if no external ingest key has been
    /// issued, seeds the one in THREATLENS_INGEST_KEY (see BootstrapSecrets).
    /// Only its hash is stored and the key itself is never logged.
    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ThreatLensDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        await db.MigrateOneAtATimeAsync();

        var alreadySeeded = await db.ApiKeys.AnyAsync(k => k.Name == InitialKeyName);
        if (alreadySeeded) return;

        var raw = BootstrapSecrets.RequireIngestKey(
            Environment.GetEnvironmentVariable(BootstrapSecrets.IngestKeyVariable));
        db.ApiKeys.Add(new ApiKey
        {
            Name = InitialKeyName,
            KeyHash = ApiKeyAuth.HashKey(raw),
            KeyPrefix = ApiKeyAuth.PrefixFor(raw),
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        logger.LogWarning("Seeded the initial ingest key from THREATLENS_INGEST_KEY");
    }
}
