namespace ThreatLens.Data;

/// First-run secrets come from the environment, never from the app. A secret
/// the app makes up has to reach a person somehow, and the only way it had was
/// the application log, where anyone who can read the logs can read it. The
/// AppHost generates both values on the first run and keeps them in its user
/// secrets; anyone running a service without Aspire sets them by hand.
public static class BootstrapSecrets
{
    public const string AdminPasswordVariable = "THREATLENS_ADMIN_PASSWORD";
    public const string IngestKeyVariable = "THREATLENS_INGEST_KEY";

    public const int MinAdminPasswordLength = 12;

    /// Characters an ingest key needs after its "tl_" label. Generated keys
    /// carry 43, so every key the app issues itself would pass.
    public const int MinIngestKeyLength = 32;

    /// The bootstrap admin's password, from THREATLENS_ADMIN_PASSWORD. Throws
    /// when it is unset or shorter than 12 characters, so a fresh install stops
    /// with a message naming the variable instead of starting with an account
    /// nobody can sign in to.
    public static string RequireAdminPassword(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < MinAdminPasswordLength)
        {
            throw new InvalidOperationException(
                "No dashboard users exist yet. Set THREATLENS_ADMIN_PASSWORD to at least 12 characters to create the first admin.");
        }
        return value;
    }

    /// The first ingest key, from THREATLENS_INGEST_KEY: "tl_" and at least 32
    /// more characters, the shape of a key the app generates. Throws otherwise,
    /// for the same reason as RequireAdminPassword.
    public static string RequireIngestKey(string? value)
    {
        if (string.IsNullOrEmpty(value)
            || !value.StartsWith(ApiKeyAuth.KeyPrefixLabel, StringComparison.Ordinal)
            || value.Length < ApiKeyAuth.KeyPrefixLabel.Length + MinIngestKeyLength)
        {
            throw new InvalidOperationException(
                "No ingest key has been issued yet. Set THREATLENS_INGEST_KEY to tl_ followed by at least 32 characters to create the first one.");
        }
        return value;
    }
}
