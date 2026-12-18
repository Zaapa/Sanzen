using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-292 (SERVER_DEDICATO §2.3): <c>server.json</c>. Ogni campo ha il suo valore di base salvo <c>schemaVersion</c>; un campo
/// sbagliato o sconosciuto ferma l'avvio col suo motivo; la partita creata si riscrive nel file senza toccare il resto.
/// </summary>
public sealed class ServerConfigTests
{
    [Fact]
    public void OnlyTheVersion_GivesTheDefaults()
    {
        var read = ServerConfig.Read("""{ "schemaVersion": 1 }""");

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(ServerConfig.Default, read.Value);
        Assert.Null(read.Value.CampaignId);
        Assert.Equal((27480, "0.0.0.0", "chiave-server"), (read.Value.Port, read.Value.BindAddress, read.Value.RelayKeyFile));
        Assert.Equal((true, 5.0, 48, true), (read.Value.AcceptNewMembers, read.Value.AutosaveMinutes, read.Value.BackupsKept, read.Value.PauseWhenEmpty));
    }

    [Fact]
    public void EveryField_IsRead()
    {
        var id = Guid.NewGuid();
        var read = ServerConfig.Read($$"""
            {
              "schemaVersion": 1, "campaign": "{{id:D}}", "campaignName": "Il server", "port": 42500, "bindAddress": "127.0.0.1",
              "relayKeyFile": "/var/lib/sanzen-server/chiave-server", "relayMatch": 7, "relayAddress": "127.0.0.1",
              "relayClientPort": 42510, "relayControlPort": 42511, "acceptNewMembers": false, "autosaveMinutes": 0.1,
              "backupsKept": 3, "pauseWhenEmpty": false
            }
            """);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            new ServerConfig(id, "Il server", 42500, "127.0.0.1", "/var/lib/sanzen-server/chiave-server", 7, "127.0.0.1", 42510, 42511, false, 0.1, 3, false),
            read.Value);
    }

    [Theory]
    [InlineData("""{ }""", "schemaVersion")]
    [InlineData("""{ "schemaVersion": 2 }""", "schemaVersion")]
    [InlineData("""{ "schemaVersion": 1, "campagna": "nuova" }""", "campagna")]
    [InlineData("""{ "schemaVersion": 1, "campaign": "vecchia" }""", "campaign")]
    [InlineData("""{ "schemaVersion": 1, "campaignName": "  " }""", "campaignName")]
    [InlineData("""{ "schemaVersion": 1, "port": 80 }""", "port")]
    [InlineData("""{ "schemaVersion": 1, "port": "27480" }""", "port")]
    [InlineData("""{ "schemaVersion": 1, "bindAddress": "localhost" }""", "bindAddress")]
    [InlineData("""{ "schemaVersion": 1, "relayAddress": "0.0.0.0" }""", "relayAddress")]
    [InlineData("""{ "schemaVersion": 1, "relayMatch": 0 }""", "relayMatch")]
    [InlineData("""{ "schemaVersion": 1, "acceptNewMembers": "no" }""", "acceptNewMembers")]
    [InlineData("""{ "schemaVersion": 1, "autosaveMinutes": 0 }""", "autosaveMinutes")]
    [InlineData("""{ "schemaVersion": 1, "backupsKept": 0 }""", "backupsKept")]
    [InlineData("""{ "schemaVersion": 1, "relayKeyFile": "" }""", "relayKeyFile")]
    [InlineData("""[ 1 ]""", "oggetto")]
    [InlineData("""{ "schemaVersion": 1, }""", "JSON")]
    public void AWrongFile_StopsWithItsReason(string text, string reason)
    {
        var read = ServerConfig.Read(text);

        Assert.False(read.IsSuccess);
        Assert.All(read.Errors, error => Assert.Equal(ServerConfig.Invalid, error.Code));
        Assert.Contains(read.Errors, error => error.Detail.Contains(reason, StringComparison.Ordinal));
    }

    [Fact]
    public void TheNewCampaign_IsWrittenBack_AndTheRestStays()
    {
        var id = Guid.NewGuid();
        var text = ServerConfig.WithCampaign("""{ "schemaVersion": 1, "campaign": "nuova", "acceptNewMembers": false, "backupsKept": 3 }""", id);
        var read = ServerConfig.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(ServerConfig.Default with { CampaignId = id, AcceptNewMembers = false, BackupsKept = 3 }, read.Value);
    }
}
