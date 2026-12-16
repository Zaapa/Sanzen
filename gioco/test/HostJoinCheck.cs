using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.Tests.Net;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-009, dalla scena principale e col controller o la tastiera: «Ospita» apre la partita
/// scelta, mostra il codice d'invito (che si copia e che decodificato dà indirizzo e porta d'ascolto),
/// l'esito dell'apertura della porta col router finto (se non riesce, la guida alla rete privata
/// virtuale, in italiano e in inglese) e i giocatori; si entra in partita anche da soli; «Chiudi la
/// partita» libera la porta. «Unisciti» dice che cosa non va in un testo sbagliato, incolla dagli appunti
/// e, se l'ospite non risponde, resta nel menu col messaggio. Tutto sul loopback, sulla porta data da
/// strumenti/test-game dopo <c>--</c> con <c>--net-port=</c> (e le due seguenti): mai quella del gioco.
/// L'ingresso di più copie del gioco è nella prova a più processi, strumenti/test-sessione.
/// </summary>
public static class HostJoinCheck
{
    public const string NetPortArgument = "--net-port=";
    private const string CampaignName = "Valle {name}";
    private const string PublicAddress = "203.0.113.7";

    // Il tetto d'attesa dell'apertura della porta finta nei controlli «ospita:» e «router:» (SNZ-63). L'apertura gira
    // su un thread e torna al gioco con una chiamata differita: con test-game, test-net e test-sessione
    // lanciati insieme può tardare ben oltre i 3 s di prima. Scaduto il tetto, la prova lo dice con una riga
    // sola e non fa i controlli che ne dipendono.
    private const double RouterWaitSec = 20;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        var port = PortFromCommandLine();
        if (root is null || port is null)
        {
            failures.Add($"ospita: la prova non ha la cartella di prova o la porta ({SaveLocation.SavesDirArgument}… e {NetPortArgument}… dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            // La partita da ospitare nasce come la crea la persona: «Nuova partita», i due nomi, «Crea» (T-013).
            failures.AddRange(await CreateTheGameFromTheMenu(host, mainScene, port.Value));

            failures.AddRange(await HostAloneWhenTheRouterFails(host, mainScene, port.Value));
            failures.AddRange(await HostWhenTheRouterOpensThenClose(host, mainScene, port.Value));
            failures.AddRange(await JoinSaysWhatIsWrong(host, mainScene, port.Value));
            failures.AddRange(await ThePortIsRemovedFromTheRouter(host, mainScene, port.Value));
            failures.AddRange(await ARepeatedJoinIsIgnored(host, mainScene, port.Value));
        }
        finally
        {
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task<List<string>> CreateTheGameFromTheMenu(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, port, routerOpens: false);
        var menu = main.Menu!;
        menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        var creation = menu.CharacterCreation;
        menu.NewGameScreen.NameEdit.Text = CampaignName;
        menu.NewGameScreen.NameEdit.EmitSignal(LineEdit.SignalName.TextChanged, CampaignName);
        menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        creation.CharacterNameEdit.Text = "Aiko";
        creation.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, "Aiko");
        creation.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var entries = new CampaignStore(SaveLocation.OpenStorage(), main.Simulation!.Content).List();
        if (entries.Count != 1 || entries[0].Campaign is not { } campaign || campaign.Name != CampaignName
            || campaign.GameVersion != Sanzen.Core.Common.GameVersion.Current)
        {
            failures.Add($"ospita: «Nuova partita» → «Crea» non salva una partita con la versione del gioco {Sanzen.Core.Common.GameVersion.Current} (partite {entries.Count})");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> HostAloneWhenTheRouterFails(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, port, routerOpens: false);
        var menu = main.Menu!;
        var session = main.Session;
        Localization.SetLanguage("it", persist: false);

        menu.HostButton.GrabFocus();
        Press(menu, "ui_accept");
        var screen = menu.HostScreen;
        if (!screen.Picker.Visible || screen.Picker.CampaignButtons.Count != 1 || Focus(menu) != screen.Picker.CampaignButtons[0])
        {
            failures.Add("ospita: la scelta non mostra la partita salvata col focus su di essa");
            Stop(host, main);
            return failures;
        }

        Press(menu, "ui_accept");
        if (session.State != SessionState.Hosting || !screen.Lobby.Visible || Focus(menu) != screen.CopyButton)
        {
            failures.Add($"ospita: scegliere la partita non la apre (stato {session.State}, focus {Focus(menu)?.Name})");
            Stop(host, main);
            return failures;
        }

        if (!await WaitUntil(host, () => session.PortResult is not null, RouterWaitSec))
        {
            failures.Add($"ospita: attesa scaduta, col router che non apre la porta l'esito non è arrivato entro {RouterWaitSec} s (stato {session.State})");
            Stop(host, main);
            return failures;
        }

        var code = screen.InviteCode.Text;
        if (!InviteCode.TryDecode(code, out var invite) || invite!.PublicAddress is not null
            || !invite.LocalAddress.Equals(IPAddress.Loopback) || invite.Port != port)
        {
            failures.Add($"ospita: il codice d'invito a schermo «{code}» non dà 127.0.0.1:{port} senza indirizzo pubblico");
        }

        if (!screen.LobbyTitle.Text.Contains(CampaignName, StringComparison.Ordinal))
        {
            failures.Add($"ospita: il titolo non nomina la partita aperta («{screen.LobbyTitle.Text}»)");
        }

        var portText = port.ToString(CultureInfo.InvariantCulture);
        if (!screen.PortStatus.Text.Contains("non riuscita", StringComparison.Ordinal)
            || !screen.PortStatus.Text.Contains("nessun router compatibile", StringComparison.Ordinal)
            || !screen.Guide.Visible || !screen.Guide.Text.Contains("Tailscale", StringComparison.Ordinal)
            || !screen.Guide.Text.Contains($":{portText}", StringComparison.Ordinal)
            || !screen.Guide.Text.Contains("README", StringComparison.Ordinal))
        {
            failures.Add($"ospita: col router che non apre la porta non lo dice o non indica la guida («{screen.PortStatus.Text}» / «{screen.Guide.Text}»)");
        }

        Localization.SetLanguage("en", persist: false);
        if (!screen.PortStatus.Text.Contains("failed", StringComparison.Ordinal) || !screen.Guide.Text.Contains("virtual private network", StringComparison.Ordinal)
            || !screen.Players.Text.StartsWith("Players: 1/4", StringComparison.Ordinal))
        {
            failures.Add($"ospita: in inglese l'esito della porta, la guida o i giocatori non si traducono («{screen.PortStatus.Text}» / «{screen.Players.Text}»)");
        }

        Localization.SetLanguage("it", persist: false);
        if (screen.Players.Text != "Giocatori: 1/4" || !screen.Addresses.Text.Contains("127.0.0.1", StringComparison.Ordinal))
        {
            failures.Add($"ospita: giocatori o indirizzi sbagliati («{screen.Players.Text}» / «{screen.Addresses.Text}»)");
        }

        // «Copia»: il codice va negli appunti.
        var copied = string.Empty;
        screen.CopyToClipboard = text => copied = text;
        Press(menu, "ui_accept");
        if (copied != code || !screen.Copied.Visible)
        {
            failures.Add($"ospita: «Copia» non mette il codice negli appunti («{copied}»)");
        }

        // Da soli: «Entra in partita» porta alla scena di prova, la partita resta aperta, nessun altro collegato.
        screen.PlayButton.GrabFocus();
        Press(menu, "ui_accept");
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Menu is not null || main.World.GetChildCount() != 1 || main.World.GetChild(0).GetNodeOrNull<PlayerController>("Player") is null)
        {
            failures.Add("ospita: «Entra in partita» non porta da soli alla scena di prova col personaggio");
        }

        if (session.State != SessionState.Hosting || session.PlayerCount != 1 || !main.Multiplayer.IsServer() || main.Multiplayer.GetPeers().Length != 0)
        {
            failures.Add($"ospita: da soli la partita non resta aperta con un giocatore (stato {session.State}, giocatori {session.PlayerCount})");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> HostWhenTheRouterOpensThenClose(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, port, routerOpens: true);
        var menu = main.Menu!;
        var session = main.Session;
        var screen = menu.HostScreen;

        // La porta della prova di prima è libera: la partita si riapre sulla stessa porta.
        menu.HostButton.GrabFocus();
        Press(menu, "ui_accept");
        Press(menu, "ui_accept");
        if (!await WaitUntil(host, () => session.PortResult is not null, RouterWaitSec))
        {
            failures.Add($"ospita: attesa scaduta, col router che apre la porta l'esito non è arrivato entro {RouterWaitSec} s (stato {session.State})");
            Stop(host, main);
            return failures;
        }

        if (session.State != SessionState.Hosting || session.PortResult is not { Success: true })
        {
            failures.Add($"ospita: col router che apre la porta la partita non si apre (stato {session.State})");
            Stop(host, main);
            return failures;
        }

        if (!InviteCode.TryDecode(screen.InviteCode.Text, out var invite) || !Equals(invite!.PublicAddress, IPAddress.Parse(PublicAddress))
            || !invite.LocalAddress.Equals(IPAddress.Loopback))
        {
            failures.Add($"ospita: col router che apre la porta il codice «{screen.InviteCode.Text}» non porta l'indirizzo pubblico {PublicAddress}");
        }

        if (!screen.PortStatus.Text.Contains("aperta sul router", StringComparison.Ordinal) || screen.Guide.Visible)
        {
            failures.Add($"ospita: col router che apre la porta l'esito è «{screen.PortStatus.Text}» (guida a schermo: {screen.Guide.Visible})");
        }

        // «Chiudi la partita» col tasto di annullamento: si torna alla scelta e la porta si libera.
        Press(menu, "ui_cancel");
        if (session.State != SessionState.Idle || !screen.Picker.Visible || screen.Lobby.Visible)
        {
            failures.Add($"ospita: l'annullamento non chiude la partita aperta (stato {session.State})");
        }

        Press(menu, "ui_accept");
        if (session.State != SessionState.Hosting)
        {
            failures.Add("ospita: dopo «Chiudi la partita» la stessa porta non si riapre");
        }

        screen.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (session.State != SessionState.Idle)
        {
            failures.Add("ospita: «Chiudi la partita» non chiude la partita");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> JoinSaysWhatIsWrong(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, port, routerOpens: false);
        var menu = main.Menu!;
        var session = main.Session;
        var screen = menu.JoinScreen;
        Localization.SetLanguage("it", persist: false);
        menu.JoinButton.GrabFocus();
        Press(menu, "ui_accept");

        foreach (var (text, expected) in new[]
        {
            ("casa-di-mario", "Indirizzo non valido"),
            ("SNZ-AEAAAAAA", "Codice d'invito non valido"),
            ("  ", "Scrivi il codice d'invito o l'indirizzo dell'ospite"),
        })
        {
            screen.Address.Text = text;
            screen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!screen.Status.Visible || !screen.Status.Text.Contains(expected, StringComparison.Ordinal) || session.State != SessionState.Idle || main.Menu is null)
            {
                failures.Add($"unisciti: con «{text}» il messaggio è «{screen.Status.Text}», atteso «{expected}», e si resta nel menu");
            }
        }

        Localization.SetLanguage("en", persist: false);
        if (!screen.Status.Text.Contains("Write the invite code", StringComparison.Ordinal))
        {
            failures.Add($"unisciti: cambiando lingua il messaggio non si traduce («{screen.Status.Text}»)");
        }

        Localization.SetLanguage("it", persist: false);

        // «Incolla»: dagli appunti nel campo, e il focus passa a «Unisciti».
        var unreachable = $"127.0.0.1:{port + 2}";
        screen.ReadClipboard = () => $"  {unreachable}\n";
        screen.PasteButton.GrabFocus();
        Press(menu, "ui_accept");
        if (screen.Address.Text != unreachable || Focus(menu) != screen.JoinButton)
        {
            failures.Add($"unisciti: «Incolla» non mette nel campo il testo degli appunti («{screen.Address.Text}», focus {Focus(menu)?.Name})");
        }

        // Nessuno ascolta su quella porta: dopo l'attesa, il messaggio, e si resta nel menu.
        Press(menu, "ui_accept");
        if (session.State != SessionState.Connecting || !screen.Status.Text.Contains("in corso", StringComparison.Ordinal))
        {
            failures.Add($"unisciti: il collegamento non parte («{screen.Status.Text}», stato {session.State})");
        }

        await WaitUntil(host, () => session.State == SessionState.Idle, 12);
        if (session.State != SessionState.Idle || main.Menu is null || !screen.Visible
            || !screen.Status.Text.Contains("L'ospite non risponde", StringComparison.Ordinal) || main.World.GetChildCount() != 0)
        {
            failures.Add($"unisciti: senza ospite non si resta nel menu col messaggio («{screen.Status.Text}», stato {session.State})");
        }

        Stop(host, main);
        return failures;
    }

    // La mappatura sul router è della partita che l'ha aperta: si toglie chiudendo la partita, cambiando
    // sessione (anche mentre l'apertura è in corso) e uscendo dal gioco, anche a metà apertura.
    private static async Task<List<string>> ThePortIsRemovedFromTheRouter(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var router = new FakeRouter(true, PublicAddress);
        var main = await Start(host, mainScene, port, router);
        var menu = main.Menu!;
        var session = main.Session;
        var screen = menu.HostScreen;

        // 1. Chiudere la partita toglie la porta.
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        screen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        if (!await WaitUntil(host, () => session.PortResult is not null, RouterWaitSec))
        {
            failures.Add($"router: attesa scaduta, l'apertura della porta finta dopo «Ospita» non è finita entro {RouterWaitSec} s");
            Stop(host, main);
            return failures;
        }

        if (!router.IsMapped(port))
        {
            failures.Add("router: aperta la partita, la porta non è aperta sul router finto");
        }

        screen.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (router.IsMapped(port) || router.CloseCalls != 1)
        {
            failures.Add($"router: «Chiudi la partita» non toglie la porta (mappature {router.Mapped}, chiusure {router.CloseCalls})");
        }

        // 2. Cambio di sessione mentre la porta si apre: la prima si annulla e non tocca la seconda.
        router.OpenDelayMsec = 600;
        screen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        screen.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (router.OpensInProgress != 0 || router.IsMapped(port))
        {
            failures.Add($"router: chiudendo durante l'apertura, l'apertura resta in corso ({router.OpensInProgress}) o la porta aperta");
        }

        router.OpenDelayMsec = 0;
        screen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        if (!await WaitUntil(host, () => session.PortResult is not null, RouterWaitSec))
        {
            failures.Add($"router: attesa scaduta, l'apertura della porta finta dopo il cambio di sessione non è finita entro {RouterWaitSec} s");
            Stop(host, main);
            return failures;
        }

        await Delay(host, 1.0);
        if (session.PortResult is not { Success: true } || !router.IsMapped(port) || router.OpenCalls != 3)
        {
            failures.Add($"router: dopo un cambio di sessione la porta della seconda non resta aperta (mappature {router.Mapped}, aperture {router.OpenCalls})");
        }

        // 3. Uscita dal gioco a partita aperta: la porta si toglie.
        Stop(host, main);
        if (router.IsMapped(port))
        {
            failures.Add("router: uscendo dal gioco a partita aperta la porta resta aperta");
        }

        // 4. Uscita dal gioco mentre la porta si apre: nessuna apertura resta in corso e nessuna porta aperta.
        router.OpenDelayMsec = 600;
        main = await Start(host, mainScene, port, router);
        main.Menu!.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        main.Menu.HostScreen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        Stop(host, main);
        if (router.OpensInProgress != 0 || router.IsMapped(port))
        {
            failures.Add($"router: uscendo durante l'apertura resta un'apertura in corso ({router.OpensInProgress}) o la porta aperta");
        }

        await Delay(host, 1.0);
        if (router.IsMapped(port) || router.OpenCalls != 4)
        {
            failures.Add($"router: dopo l'uscita durante l'apertura la porta è aperta (aperture {router.OpenCalls})");
        }

        return failures;
    }

    // Un client già accolto che rimanda l'ingresso: l'ospite lo ignora, senza un secondo CompleteAuth
    // (che il motore scriverebbe come errore, e test-game fallirebbe) e senza contarlo due volte.
    private static async Task<List<string>> ARepeatedJoinIsIgnored(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, port, routerOpens: false);
        var session = main.Session;
        main.Menu!.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        main.Menu.HostScreen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);

        // Un client grezzo, con la sua MultiplayerAPI, nello stesso processo: manda l'ingresso due volte.
        var client = new Node { Name = "RepeatingClient" };
        host.AddChild(client);
        var api = new SceneMultiplayer();
        host.GetTree().SetMultiplayer(api, client.GetPath());
        var request = JoinRequest.From(session.Identity!, Guid.NewGuid(), "doppio").ToBytes();
        var replies = 0;
        var connected = false;
        api.PeerAuthenticating += id =>
        {
            api.SendAuth((int)id, request);
            api.SendAuth((int)id, request);
        };
        api.AuthCallback = Callable.From<int, byte[]>((id, data) =>
        {
            replies++;
            if (replies == 1 && JoinReply.FromBytes(data).IsAccepted)
            {
                api.CompleteAuth(id);
            }
        });
        api.ConnectedToServer += () => connected = true;
        var peer = new ENetMultiplayerPeer();
        peer.SetBindIP("127.0.0.1");
        peer.CreateClient("127.0.0.1", port, 0, 0, 0, port + 1);
        api.MultiplayerPeer = peer;

        await WaitUntil(host, () => connected && session.JoinedPlayers.Count == 1, 5);
        await Delay(host, 0.5);
        if (!connected || replies != 1 || session.PlayerCount != 2 || session.JoinedPlayers.Count != 1 || main.Multiplayer.GetPeers().Length != 1)
        {
            failures.Add($"ingresso ripetuto: collegato {connected}, risposte {replies}, giocatori {session.PlayerCount}, peer {main.Multiplayer.GetPeers().Length}");
        }

        api.MultiplayerPeer = new OfflineMultiplayerPeer();
        peer.Close();
        host.GetTree().SetMultiplayer(null, client.GetPath());
        host.RemoveChild(client);
        client.Free();
        await Delay(host, 0.3);
        Stop(host, main);
        return failures;
    }

    private static async Task Delay(Node host, double seconds) =>
        await host.ToSignal(host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    internal static int? PortFromCommandLine()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith(NetPortArgument, StringComparison.Ordinal)
                && int.TryParse(argument[NetPortArgument.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                && port is > 1024 and < 65533 && port != NetProtocol.DefaultPort)
            {
                return port;
            }
        }

        return null;
    }

    private static Task<Main> Start(Node host, PackedScene mainScene, int port, bool routerOpens) =>
        Start(host, mainScene, port, new FakeRouter(routerOpens, PublicAddress));

    private static async Task<Main> Start(Node host, PackedScene mainScene, int port, FakeRouter router)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        main.Session.Settings = NetworkSettings.Loopback(port, port + 1);
        main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(router));
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    /// <summary>Aspetta la condizione al più <paramref name="timeoutSec"/> secondi: vero se si è avverata, falso se il tempo è scaduto.</summary>
    private static async Task<bool> WaitUntil(Node host, Func<bool> condition, double timeoutSec)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(timeoutSec * 1000);
        while (!condition())
        {
            if (Time.GetTicksMsec() >= deadline)
            {
                return false;
            }

            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return true;
    }

    private static Control? Focus(MainMenu menu) => menu.GetViewport().GuiGetFocusOwner();

    private static void Press(MainMenu menu, string action)
    {
        var viewport = menu.GetViewport();
        viewport.PushInput(new InputEventAction { Action = action, Pressed = true });
        viewport.PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
