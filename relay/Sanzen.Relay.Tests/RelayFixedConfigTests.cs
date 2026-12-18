using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// SNZ-295 (SERVER_DEDICATO.md §6.4 punto 1; K-3 del parere di sicurezza): la partita fissa nella configurazione. Al più una; segreto e
/// chiave del server in due file; il relay non parte (codice 2, senza il contenuto) se un file manca o non è una chiave, o se la
/// chiave del server è quella del gruppo.
/// </summary>
public sealed class RelayFixedConfigTests
{
    [Fact]
    public void TheExample_ShowsTheFixedMatch_WithFilesAndNoSecret()
    {
        var json = File.ReadAllText(Path.Combine(RepositoryPaths.Relay, "relay.esempio.json"));

        var options = RelayConfig.Parse(json, out var error);

        Assert.Null(error);
        var entry = Assert.Single(options!.FixedMatches);
        Assert.NotEqual(0u, entry.MatchNumber);
        Assert.Equal(("/etc/sanzen-relay/segreto-server", "/etc/sanzen-relay/chiave-server", 4), (entry.SecretFile, entry.ServerKeyFile, entry.MaxLinks));
        Assert.Equal(12, options.Limits.FixedLeaseHours);
    }

    [Theory]
    [InlineData("""{ "groupKeyFile": "k", "fixedMatches": [ { "matchNumber": 1, "secretFile": "s", "serverKeyFile": "c" }, { "matchNumber": 2, "secretFile": "s", "serverKeyFile": "c" } ] }""", "al più una")]
    [InlineData("""{ "groupKeyFile": "k", "fixedMatches": [ { "matchNumber": 0, "secretFile": "s", "serverKeyFile": "c" } ] }""", "matchNumber")]
    [InlineData("""{ "groupKeyFile": "k", "fixedMatches": [ { "matchNumber": 1, "serverKeyFile": "c" } ] }""", "secretFile")]
    [InlineData("""{ "groupKeyFile": "k", "fixedMatches": [ { "matchNumber": 1, "secretFile": "s", "serverKeyFile": "c", "maxLinks": 9 } ] }""", "maxLinks")]
    [InlineData("""{ "groupKeyFile": "k", "fixedMatches": [ { "matchNumber": 1, "secretFile": "s", "serverKeyFile": "c", "secret": "0011223344556677" } ] }""", "JSON")]
    [InlineData("""{ "groupKeyFile": "k", "limits": { "fixedLeaseHours": 1 } }""", "fixedLeaseHours")]
    public void AnInvalidFixedMatch_SaysWhy(string json, string expected)
    {
        Assert.Null(RelayConfig.Parse(json, out var error));
        Assert.Contains(expected, error, StringComparison.Ordinal);
        Assert.DoesNotContain("0011223344556677", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AServerKeyEqualToTheGroupKey_StopsTheRelayWithCode2_WithoutTheKey()
    {
        var (code, log) = await Run(serverKey: Convert.ToHexString(RelayHarness.Key));

        Assert.Equal(2, code);
        Assert.Contains(log.Lines, l => l.StartsWith("partita fissa non valida", StringComparison.Ordinal) && l.Contains("uguale alla chiave del gruppo", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Lines, l => l.Contains(Convert.ToHexString(RelayHarness.Key), StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(null, "0123456789abcdef")]
    [InlineData("a0a1a2a3a4a5a6a7a8a9aaabacadaeaf", null)]
    [InlineData("a0a1a2a3a4a5a6a7a8a9aaabacadae", "0123456789abcdef")]
    [InlineData("a0a1a2a3a4a5a6a7a8a9aaabacadaeaf", "0123456789abcdefaa")]
    public async Task AMissingOrMalformedFile_StopsTheRelayWithCode2_WithoutItsContent(string? serverKey, string? secret)
    {
        var (code, log) = await Run(serverKey, secret);

        Assert.Equal(2, code);
        Assert.Contains(log.Lines, l => l.StartsWith("partita fissa non valida", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Lines, l => l.Contains("a0a1a2", StringComparison.Ordinal) || l.Contains("01234567", StringComparison.Ordinal));
    }

    [Fact]
    public void TheFilesOfTheFixedMatch_AreRead()
    {
        var secretFile = TestFiles.NewPath("segreto");
        var keyFile = TestFiles.NewPath("chiave-server");
        try
        {
            File.WriteAllText(secretFile, "0badc0de5ec2e7aa\n");
            File.WriteAllText(keyFile, Convert.ToHexString(RelayHarness.ServerKey));
            var options = new RelayOptions { FixedMatches = [new FixedMatchOptions { MatchNumber = 7, SecretFile = secretFile, ServerKeyFile = keyFile }] };

            var loaded = Assert.Single(RelayConfig.LoadFixedMatches(options, RelayHarness.Key, out var error)!);

            Assert.Null(error);
            Assert.Equal((7u, RelayHarness.FixedSecret, 4), (loaded.Number, loaded.Secret, loaded.MaxLinks));
            Assert.Equal(RelayHarness.ServerKey, loaded.ServerKey);
            Assert.DoesNotContain("0BADC0DE", loaded.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(secretFile);
            File.Delete(keyFile);
        }
    }

    private static async Task<(int Code, ListLog Log)> Run(string? serverKey, string? secret = "0123456789abcdef")
    {
        var config = TestFiles.NewPath("relay.json");
        var group = TestFiles.NewPath("chiave-gruppo");
        var key = TestFiles.NewPath("chiave-server");
        var secretFile = TestFiles.NewPath("segreto");
        var log = new ListLog();
        try
        {
            await File.WriteAllTextAsync(group, Convert.ToHexString(RelayHarness.Key));
            if (serverKey is not null)
            {
                await File.WriteAllTextAsync(key, serverKey);
            }

            if (secret is not null)
            {
                await File.WriteAllTextAsync(secretFile, secret);
            }

            await File.WriteAllTextAsync(config, $$"""
                { "listenAddress": "127.0.0.1", "clientPort": 49975, "controlPort": 49976, "linkPortFirst": 49977, "linkPortLast": 49978,
                  "groupKeyFile": {{System.Text.Json.JsonSerializer.Serialize(group)}},
                  "fixedMatches": [ { "matchNumber": 7, "secretFile": {{System.Text.Json.JsonSerializer.Serialize(secretFile)}}, "serverKeyFile": {{System.Text.Json.JsonSerializer.Serialize(key)}} } ] }
                """);

            var code = await RelayApp.RunAsync(["--config", config], log, TimeProvider.System, CancellationToken.None);
            return (code, log);
        }
        finally
        {
            foreach (var file in new[] { config, group, key, secretFile })
            {
                File.Delete(file);
            }
        }
    }
}
