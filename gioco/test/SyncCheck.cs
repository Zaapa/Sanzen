using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.Tests.Net;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-010, in un processo solo: la scena di gioco senza sessione (da soli dal menu) non
/// sincronizza niente (gli oggetti a terra da soli sono in <see cref="InventoryScreenCheck"/>); ospitando sul loopback, l'ospite ha la sua pedina per gli altri (nascosta a lui)
/// che segue il personaggio locale, fa nascere e toglie entità di prova, e decide le raccolte: la prima
/// richiesta prende l'oggetto, che sparisce, la seconda è rifiutata; un'entità che non si raccoglie resta.
/// Ciò che passa fra più processi (client, pedine, tempi, confronto degli stati) è nella prova di
/// livello 3, strumenti/test-sync.
/// </summary>
public static class SyncCheck
{
    private const string CampaignName = "Prova T-010";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        var port = PortFromCommandLine();
        if (root is null || port is null)
        {
            failures.Add("sincronizzazione: la prova non ha la cartella di prova o la porta dopo --");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        try
        {
            failures.AddRange(await AloneFromTheMenuNothingIsReplicated(host, mainScene));
            failures.AddRange(await TheHostDecidesEntitiesAndPickups(host, mainScene, port.Value));
        }
        finally
        {
            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }

        return failures;
    }

    private static async Task<List<string>> AloneFromTheMenuNothingIsReplicated(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        main.StartsInTestScene = true;
        host.AddChild(main);
        await NextFrame(host);
        main.StartTestPlay();
        await NextFrame(host);
        var match = main.World.GetChild(0).GetNodeOrNull<MatchSync>("Match");
        if (match is null || match.IsHost || match.IsClient || match.Avatars.Count != 0 || match.Present.Count != 0)
        {
            failures.Add("sincronizzazione: senza sessione la scena di gioco non deve sincronizzare né avere pedine o altri personaggi");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> TheHostDecidesEntitiesAndPickups(Node host, PackedScene mainScene, int port)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        main.StartsInTestScene = true;
        main.EntityKinds.Register(TestMover.Kind, TestMover.Create);
        main.EntityKinds.Register(TestMover.PickupKind, TestMover.CreatePickup);
        host.AddChild(main);
        await NextFrame(host);
        main.Session.Settings = NetworkSettings.Loopback(port, port + 1);
        main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
        var store = new CampaignStore(SaveLocation.OpenStorage(), main.Simulation!.Content);
        var campaignId = Guid.NewGuid();
        store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now);
        if (main.Session.Host(campaignId) is { } error)
        {
            failures.Add($"sincronizzazione: l'ospite non apre la partita ({error})");
            Stop(host, main);
            return failures;
        }

        main.StartTestPlay();
        await NextFrame(host);
        var play = main.World.GetChild(0);
        var match = play.GetNode<MatchSync>("Match");
        var player = play.GetNode<Node3D>("Player");

        // La pedina dell'ospite: per gli altri, nascosta qui, segue il personaggio locale.
        player.GlobalPosition = new Vector3(2, 0, -1);
        await PhysicsFrames(host, 3);
        if (!match.IsHost || !match.Avatars.TryGetValue(1, out var avatar) || avatar.Visible
            || avatar.Position.DistanceTo(player.GlobalPosition) > 0.001f || MatchSync.BodyOf(avatar).History.Latest is not { } latest
            || Math.Abs(latest.X - 2f) > 0.001f)
        {
            failures.Add("sincronizzazione: l'ospite non ha la sua pedina nascosta che segue il personaggio locale");
        }

        // Le entità: nascono, si muovono sull'ospite, si tolgono; un tipo non registrato è un difetto.
        var picked = new List<(int Id, string Kind, int Peer)>();
        var rejected = new List<(int Id, int Peer, ClaimResult Result)>();
        match.ItemPickedUp += (id, kind, peer) => picked.Add((id, kind, peer));
        match.PickupRejected += (id, peer, result) => rejected.Add((id, peer, result));
        var mover = match.SpawnEntity(TestMover.Kind, new Vector3(-3, 0, 0), 0, false);
        var item = match.SpawnEntity(TestMover.PickupKind, new Vector3(1, 0, 1), 0, true);
        var moverNode = match.Entities.GetValueOrDefault(mover);
        var start = moverNode?.Position ?? Vector3.Zero;
        await PhysicsFrames(host, 6);
        if (moverNode is null || !match.Entities.ContainsKey(item) || moverNode.Position.DistanceTo(start) < 0.01f
            || MatchSync.BodyOf(moverNode).NetState.Length != 10)
        {
            failures.Add("sincronizzazione: le entità di prova non nascono o quella che si muove resta ferma");
        }

        try
        {
            match.SpawnEntity("tipo_che_non_ce", Vector3.Zero, 0, false);
            failures.Add("sincronizzazione: un tipo di entità non registrato deve essere rifiutato");
        }
        catch (ArgumentException)
        {
        }

        // La raccolta: la prima richiesta prende l'oggetto, la seconda no; ciò che non si raccoglie resta.
        match.RequestPickup(item);
        match.RequestPickup(item);
        match.RequestPickup(mover);
        await NextFrame(host);
        await NextFrame(host);
        if (picked.Count != 1 || picked[0] != (item, TestMover.PickupKind, 1) || match.Entities.ContainsKey(item)
            || rejected.Count != 2 || rejected[0] != (item, 1, ClaimResult.AlreadyTaken) || rejected[1] != (mover, 1, ClaimResult.NotCollectible)
            || !match.Entities.ContainsKey(mover))
        {
            failures.Add($"sincronizzazione: raccolta sbagliata (prese {picked.Count}, rifiuti {string.Join(", ", rejected)})");
        }

        // Il nemico «ucciso»: tolto una volta sola.
        var removed = match.RemoveEntity(mover);
        await NextFrame(host);
        if (!removed || match.Entities.ContainsKey(mover) || match.RemoveEntity(mover) || StillInTree(moverNode))
        {
            failures.Add("sincronizzazione: l'entità tolta dall'ospite resta, o si toglie due volte");
        }

        Stop(host, main);
        return failures;
    }

    private static bool StillInTree(Node? node) => node is not null && GodotObject.IsInstanceValid(node) && node.IsInsideTree();

    internal static int? PortFromCommandLine()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith(HostJoinCheck.NetPortArgument, StringComparison.Ordinal)
                && int.TryParse(argument[HostJoinCheck.NetPortArgument.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                && port is > 1024 and < 65533 && port != NetProtocol.DefaultPort)
            {
                return port;
            }
        }

        return null;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static async Task NextFrame(Node host) => await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
