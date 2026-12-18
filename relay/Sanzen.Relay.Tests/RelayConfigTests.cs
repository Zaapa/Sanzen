using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// La configurazione da file (relay/relay.esempio.json), la chiave del gruppo in un file a parte e mai nel
/// repository, l'interruttore che spegne il relay.
/// </summary>
public sealed partial class RelayConfigTests
{
    [Fact]
    public void TheExample_IsValid_WithThePortsAndLimitsOfRelayMd()
    {
        var json = File.ReadAllText(Path.Combine(RepositoryPaths.Relay, "relay.esempio.json"));

        var options = RelayConfig.Parse(json, out var error);

        Assert.Null(error);
        Assert.True(options!.Enabled);
        Assert.Equal((27450, 27451, 27460, 27475), (options.ClientPort, options.ControlPort, options.LinkPortFirst, options.LinkPortLast));
        Assert.Equal(new RelayLimits(), options.Limits);
        Assert.Equal(
            (4, 1, 4, 6.0, 30, 12.0, 5, 5, 60, 10, 60),
            (options.Limits.MaxMatches, options.Limits.MaxMatchesPerHostAddress, options.Limits.MaxLinksPerMatch, options.Limits.MatchMbitPerSecond,
             options.Limits.IdleSeconds, options.Limits.MaxMatchHours, options.Limits.RequestsPerSecond, options.Limits.FailuresBeforeBlock,
             options.Limits.FailureWindowSeconds, options.Limits.BlockMinutes, options.Limits.ClockSkewSeconds));
    }

    [Fact]
    public void AKeyWrittenInTheConfiguration_IsAnError()
    {
        const string json = """{ "groupKeyFile": "/etc/k", "groupKey": "00112233445566778899aabbccddeeff" }""";

        Assert.Null(RelayConfig.Parse(json, out var error));
        Assert.NotNull(error);
        Assert.DoesNotContain("00112233", error, StringComparison.Ordinal);
    }

    [Fact]
    public void NoFileInRelay_ContainsSomethingShapedLikeAGroupKey()
    {
        var files = Directory.EnumerateFiles(RepositoryPaths.Relay, "*", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "bin" or "obj"))
            .ToList();
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var key = KeyShaped().Matches(text).Select(m => m.Value)
                .FirstOrDefault(v => !RelayHarness.Key.AsSpan().SequenceEqual(Convert.FromHexString(v))
                    && !RelayHarness.ServerKey.AsSpan().SequenceEqual(Convert.FromHexString(v)) && !IsTestKey(v));
            Assert.True(key is null, $"{Path.GetRelativePath(RepositoryPaths.Root, file)} contiene 32 cifre esadecimali: una chiave?");
        }
    }

    [Theory]
    [InlineData("""{ "listenAddress": "::1", "groupKeyFile": "k" }""", "IPv4")]
    [InlineData("""{ "clientPort": 80, "groupKeyFile": "k" }""", "1024")]
    [InlineData("""{ "controlPort": 27460, "groupKeyFile": "k" }""", "diverse")]
    [InlineData("""{ "enabled": true }""", "groupKeyFile")]
    [InlineData("""{ "groupKeyFile": "k", "limits": { "maxLinksPerMatch": 9 } }""", "maxLinksPerMatch")]
    [InlineData("""{ "groupKeyFile": "k", "limits": { "matchMbitPerSecond": 0 } }""", "matchMbitPerSecond")]
    public void AnInvalidConfiguration_SaysWhy(string json, string expected)
    {
        Assert.Null(RelayConfig.Parse(json, out var error));
        Assert.Contains(expected, error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGroupKey_IsRead_From32HexDigits()
    {
        var file = TestFiles.NewPath("chiave");
        try
        {
            File.WriteAllText(file, "  0f1e2d3c4b5a69788796a5b4c3d2e1f0\n");
            Assert.Equal(RelayHarness.Key, RelayConfig.LoadGroupKey(file, out _));

            File.WriteAllText(file, "0f1e2d3c4b5a69788796a5b4c3d2e1");
            Assert.Null(RelayConfig.LoadGroupKey(file, out var error));
            Assert.DoesNotContain("0f1e2d", error, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task TheSwitch_EnabledFalse_OpensNoPortAndStopsOnRequest()
    {
        const int port = 49981;
        var config = TestFiles.NewPath("relay.json");
        var log = new ListLog();
        try
        {
            await File.WriteAllTextAsync(config, $$"""
                { "enabled": false, "listenAddress": "127.0.0.1", "clientPort": {{port}}, "controlPort": {{port + 1}},
                  "linkPortFirst": {{port + 2}}, "linkPortLast": {{port + 3}} }
                """);
            using var stop = new CancellationTokenSource();
            var run = RelayApp.RunAsync(["--config", config], log, TimeProvider.System, stop.Token);
            await WaitForLine(log, "relay spento");

            // La porta client è libera: il relay spento non l'ha aperta.
            using (var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                probe.Bind(new IPEndPoint(IPAddress.Loopback, port));
            }

            await stop.CancelAsync();
            Assert.Equal(0, await run.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal("arresto", log.Lines[^1]);
        }
        finally
        {
            File.Delete(config);
        }
    }

    [Fact]
    public async Task AMissingKeyFile_StopsTheRelayWithCode2()
    {
        var config = TestFiles.NewPath("relay.json");
        var log = new ListLog();
        try
        {
            await File.WriteAllTextAsync(config, """{ "listenAddress": "127.0.0.1", "groupKeyFile": "non-esiste/chiave" }""");

            var code = await RelayApp.RunAsync(["--config", config], log, TimeProvider.System, CancellationToken.None);

            Assert.Equal(2, code);
            Assert.Contains(log.Lines, l => l.StartsWith("chiave del gruppo non valida", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(config);
        }
    }

    internal static async Task WaitForLine(ListLog log, string start)
    {
        for (var i = 0; i < 100 && !log.Lines.Any(l => l.StartsWith(start, StringComparison.Ordinal)); i++)
        {
            await Task.Delay(50);
        }

        Assert.Contains(log.Lines, l => l.StartsWith(start, StringComparison.Ordinal));
    }

    // Le chiavi delle prove nei sorgenti delle prove: dichiarate come tali, non chiavi vere.
    private static bool IsTestKey(string hex) =>
        hex.Equals("00112233445566778899AABBCCDDEEFF", StringComparison.OrdinalIgnoreCase)
        || hex.Equals("00000000000000000000000000000001", StringComparison.Ordinal);

    [GeneratedRegex(@"(?<![0-9A-Fa-f])[0-9A-Fa-f]{32}(?![0-9A-Fa-f])")]
    private static partial Regex KeyShaped();
}
