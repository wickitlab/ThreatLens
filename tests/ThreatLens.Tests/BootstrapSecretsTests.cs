using ThreatLens.Data;

namespace ThreatLens.Tests;

public class BootstrapSecretsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("eleven-char")]
    public void MissingOrShortAdminPasswordStopsStartupInsteadOfMakingOneUp(string? value)
    {
        // The Dashboard used to generate a password here and log it, which put a
        // live credential in every log store the Dashboard writes to.
        var ex = Assert.Throws<InvalidOperationException>(() => BootstrapSecrets.RequireAdminPassword(value));
        Assert.Contains(BootstrapSecrets.AdminPasswordVariable, ex.Message);
    }

    [Fact]
    public void AdminPasswordOfTwelveCharactersIsUsedAsGiven()
    {
        Assert.Equal("twelve-chars", BootstrapSecrets.RequireAdminPassword("twelve-chars"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tl_too-short")]
    [InlineData("0123456789abcdefghijklmnopqrstuvwxyzABCD")]
    public void MissingShortOrUnlabelledIngestKeyStopsStartupInsteadOfMakingOneUp(string? value)
    {
        // Same leak as the admin password: the Ingest API used to log the key it
        // generated. The unlabelled case is long enough but has no "tl_".
        var ex = Assert.Throws<InvalidOperationException>(() => BootstrapSecrets.RequireIngestKey(value));
        Assert.Contains(BootstrapSecrets.IngestKeyVariable, ex.Message);
    }

    [Fact]
    public void IngestKeyOfExactlyTheMinimumLengthIsAccepted()
    {
        var key = ApiKeyAuth.KeyPrefixLabel + new string('a', BootstrapSecrets.MinIngestKeyLength);
        Assert.Equal(key, BootstrapSecrets.RequireIngestKey(key));
    }

    [Fact]
    public void EveryKeyTheAppGeneratesPassesTheIngestKeyCheck()
    {
        // A rule stricter than GenerateKey would refuse the keys the app issues
        // itself, and the AppHost builds THREATLENS_INGEST_KEY in the same shape.
        var key = ApiKeyAuth.GenerateKey();
        Assert.Equal(key, BootstrapSecrets.RequireIngestKey(key));
    }
}
