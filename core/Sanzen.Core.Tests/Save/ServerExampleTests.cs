using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-293 (SERVER_DEDICATO §8, SICUREZZA §4.8): <c>server/server.esempio.json</c>, il modello di <c>server.json</c> che va nel pacchetto.
/// È una partita nuova, senza segreti, e ha da riempire solo il numero della partita fissa e l'indirizzo del relay: finché non li si
/// scrive il server non parte, e dice quali sono.
/// </summary>
public sealed class ServerExampleTests
{
    private static readonly string Example = Path.Combine(RepositoryPaths.Root, "server", "server.esempio.json");

    [Fact]
    public void AsShipped_StopsOnlyOnTheTwoValuesToFill()
    {
        var read = ServerConfig.Read(File.ReadAllText(Example));

        Assert.False(read.IsSuccess);
        Assert.All(read.Errors, error => Assert.Equal(ServerConfig.Invalid, error.Code));
        Assert.Collection(
            read.Errors.Select(error => error.Detail).Order(StringComparer.Ordinal),
            message => Assert.Contains("relayAddress", message, StringComparison.Ordinal),
            message => Assert.Contains("relayMatch", message, StringComparison.Ordinal));
    }

    [Fact]
    public void Filled_IsANewCampaignOnTheRelay_WithOpenEnrolment()
    {
        var text = File.ReadAllText(Example)
            .Replace("\"relayMatch\": 0", "\"relayMatch\": 31337", StringComparison.Ordinal)
            .Replace("\"IPv4 del relay\"", "\"192.0.2.10\"", StringComparison.Ordinal);

        var read = ServerConfig.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            ServerConfig.Default with { RelayMatch = 31337, RelayAddress = "192.0.2.10", RelayClientPort = 27450, RelayControlPort = 27451 },
            read.Value);
        Assert.Null(read.Value.CampaignId);
        Assert.True(read.Value.AcceptNewMembers);
        Assert.Equal(ServerConfig.DefaultKeyFile, read.Value.RelayKeyFile);
    }
}
