using System;
using System.IO;
using System.Linq;
using Godot;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Boot;

/// <summary>
/// La modalità server, prova tecnica SD-1 (SNZ-291, docs/proposte/SERVER_DEDICATO.md §2): con <c>--server</c> dopo <c>--</c> la
/// scena principale non mostra il menu. Prende la partita della cartella dei salvataggi, o ne crea una nuova senza personaggi, la
/// apre come l'ospite di oggi (anche sul relay, mai una porta sul router) ed entra nella scena senza personaggio proprio: la
/// scena decide il mondo per chi entra. Il codice d'invito intero va in un file, perché porta il segreto di partita; nel registro
/// solo la sua forma senza segreto.
/// </summary>
public partial class Main
{
    private const string ServerTag = "[Sanzen] server:";
    private const string InviteFileName = "invito.txt";

    private ServerOptions? _server;

    /// <summary>Se questo processo è il server dedicato (<c>--server</c>).</summary>
    public bool IsServer => _server is not null;

    private void StartServer()
    {
        var (options, error) = ServerOptions.Parse(OS.GetCmdlineUserArgs());
        if (options is null)
        {
            StopServer($"argomenti non validi: {error}");
            return;
        }

        _server = options;

        // Senza finestra il ciclo del motore non aspetta lo schermo: il server fa al più un fotogramma per passo della fisica.
        Engine.MaxFps = Engine.PhysicsTicksPerSecond;
        if (DisplayServer.GetName() != "headless")
        {
            GD.Print($"{ServerTag} avviato senza --headless: il server non ha bisogno della finestra");
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), Simulation!.Content);
        var campaign = ServerCampaign(store, options);
        if (campaign is null)
        {
            StopServer("nessuna partita da aprire");
            return;
        }

        var session = Session;
        session.Settings = options.Network;
        session.Transport = new RelayTransport(new EnetUpnpTransport(() => new NoPortOpener()));
        session.Relay = options.RelayFrom(session.Relay);
        if (options.GroupKeyFile is { } keyFile)
        {
            session.GroupKeySource = () => ReadKeyFile(keyFile);
        }

        session.RelayChanged += WriteInvite;
        var hosting = session.Host(campaign.CampaignId);
        if (hosting is not null)
        {
            StopServer($"la partita non si apre ({hosting})");
            return;
        }

        WriteInvite();
        EnterCampaign(Campaign ?? campaign, null);
        GD.Print($"{ServerTag} partita {campaign.CampaignId:D} aperta senza personaggio proprio su {options.Address}:{options.Port} (UDP), {campaign.Characters.Count} personaggi; relay {(session.Relay is { Address.Length: > 0 } relay ? $"{relay.Address}:{relay.ClientPort}" : "assente")}");
    }

    // La partita del server: la più recente della cartella, o una nuova senza personaggi. Una cartella con partite che non si
    // leggono non ne riceve una nuova: si ferma, e la persona guarda che cosa è successo.
    private static Campaign? ServerCampaign(CampaignStore store, ServerOptions options)
    {
        var entries = store.List();
        if (entries.FirstOrDefault(entry => entry.IsReadable) is { Campaign: { } found })
        {
            GD.Print($"{ServerTag} partita {found.CampaignId:D} «{found.Name}» ripresa dalla cartella");
            return found;
        }

        if (entries.Count > 0)
        {
            GD.PrintErr($"{ServerTag} nella cartella ci sono partite che non si leggono: {string.Join("; ", entries.Select(entry => $"{entry.DirectoryName}: {entry.Error}"))}");
            return null;
        }

        var now = DateTimeOffset.Now;
        var created = store.New(Guid.NewGuid(), options.CampaignName, GameVersion.Current, now);
        var saved = created.IsSuccess ? store.Save(created.Value, now) : created;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{ServerTag} partita nuova non creata: {string.Join("; ", saved.Errors)}");
            return null;
        }

        GD.Print($"{ServerTag} partita nuova {saved.Value.CampaignId:D} «{saved.Value.Name}» creata, senza personaggi");
        return saved.Value;
    }

    // La scena del server non ha un personaggio: la simulazione, i nemici e i comandi di prova girano lo stesso, per chi entra.
    private bool BindServerScene(Campaign campaign)
    {
        if (!IsServer || _remoteCharacter || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay || testPlay.Play is not null)
        {
            return false;
        }

        testPlay.Bind(LocalPlay.WithoutCharacter(Simulation!, GameEvents, Places.BaseCamp.LocationId, SaveCampaign, _match!.Combat!));
        GD.Print($"{ServerTag} scena della partita {campaign.CampaignId:D} pronta, senza personaggio proprio");
        return true;
    }

    private void WriteInvite()
    {
        if (_server is null || Session.Invite is not { } invite)
        {
            return;
        }

        var path = _server.InviteFile ?? Path.Combine(SaveLocation.ResolveRoot(), InviteFileName);
        try
        {
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, invite.Encode() + "\n");
            File.Move(temporary, path, overwrite: true);
            GD.Print($"{ServerTag} codice d'invito (formato {invite.Format}) scritto in {path}: {invite}");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} codice d'invito non scritto in {path}: {problem.Message}");
        }
    }

    private static string? ReadKeyFile(string file)
    {
        try
        {
            return File.ReadAllText(file).Trim();
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} chiave del gruppo non letta: {problem.Message}");
            return null;
        }
    }

    private void StopServer(string why)
    {
        GD.PrintErr($"{ServerTag} avvio fermato: {why}");
        Callable.From(() => GameExit.Quit(GetTree(), 1)).CallDeferred();
    }
}
