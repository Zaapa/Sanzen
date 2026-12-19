using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del rientro nell'ultimo punto (T-011, D-42), giocando da soli: con «Continua» il personaggio è
/// dov'era; chiudendo il gioco si salva dov'è arrivato; un punto non più valido porta al campo base; in un luogo
/// che è un dungeon i colpi non gli tolgono vita finché dura la protezione, poi sì. L'ospite e i client sono
/// nella prova di livello 3, strumenti/test-membri.
/// </summary>
public static class ReturnCheck
{
    private const float Tolerance = 0.05f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"rientro: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            await ContinueFromTheLastPoint(host, mainScene, failures);
            // ND-01, D-50: chi era in un luogo uscito dal gioco, come la regione, ricomincia davanti al portale della città.
            await AGonePlaceIsTheAltar(host, mainScene, Main.BaseCampStart with { LocationId = "regione", X = 5f }, failures);
            await AnInvalidPointIsTheBaseCamp(host, mainScene, Main.BaseCampStart with { X = 0f, Y = 0f, Z = 0f }, failures);

            // I luoghi campione ci sono solo coi comandi di prova: senza, lì il personaggio starebbe nel vuoto (SNZ-108).
            await AnInvalidPointIsTheBaseCamp(host, mainScene, Main.BaseCampStart with { X = 6f, Z = -5f }, failures, debugCommands: false);
            await AnInvalidPointIsTheBaseCamp(host, mainScene, new CharacterLocation("campo_base", 500f, 0f, 20f), failures);
            await AnInvalidPointIsTheBaseCamp(host, mainScene, Main.BaseCampStart with { X = 200f, Z = 6f }, failures, debugCommands: false);
            await AnInvalidPointIsTheBaseCamp(host, mainScene, Main.BaseCampStart with { X = 405f, Z = 15f }, failures, debugCommands: false);
            await ASamplePlaceIsThereWithDebugCommands(host, mainScene, failures);
            await ADungeonProtectsForAWhile(host, mainScene, failures);
        }
        finally
        {
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task ContinueFromTheLastPoint(Node host, PackedScene mainScene, List<string> failures)
    {
        var last = Main.BaseCampStart with { X = 6f, Z = -5f };
        var (main, campaignId) = await Continue(host, mainScene, last, null);
        var player = ((TestPlay)main.World.GetChild(0)).Player;
        if (player.GlobalPosition.DistanceTo(PointOf(last)) > Tolerance)
        {
            failures.Add($"rientro: con «Continua» il personaggio è in {player.GlobalPosition}, non dov'era ({last})");
        }

        player.GlobalPosition = new Vector3(-7f, 0f, 4f);
        await Physics(host);
        Stop(host, main);

        var (again, _) = await Continue(host, mainScene, null, campaignId);
        var back = ((TestPlay)again.World.GetChild(0)).Player.GlobalPosition;
        if (back.DistanceTo(new Vector3(-7f, 0f, 4f)) > Tolerance)
        {
            failures.Add($"rientro: chiuso il gioco e ripresa la partita, il personaggio è in {back}, non in (-7, 0, 4) dov'era arrivato");
        }

        Stop(host, again);
    }

    private static async Task AnInvalidPointIsTheBaseCamp(Node host, PackedScene mainScene, CharacterLocation last, List<string> failures, bool? debugCommands = null)
    {
        var (main, _) = await Continue(host, mainScene, last, null, debugCommands: debugCommands);
        var at = ((TestPlay)main.World.GetChild(0)).Player.GlobalPosition;
        if (at.DistanceTo(main.PointOf(main.Places.BaseCamp)) > Tolerance || main.Places.BaseCamp.LocationId != "campo_base")
        {
            failures.Add($"rientro: da un punto non più valido ({last}) il personaggio è in {at}, non al campo base");
        }

        Stop(host, main);
    }

    private static async Task AGonePlaceIsTheAltar(Node host, PackedScene mainScene, CharacterLocation last, List<string> failures)
    {
        var (main, _) = await Continue(host, mainScene, last, null);
        var at = ((TestPlay)main.World.GetChild(0)).Player.GlobalPosition;
        if (main.Places.Altar is not { } altar || altar.LocationId != "citta" || at.DistanceTo(main.PointOf(altar)) > Tolerance)
        {
            failures.Add($"rientro: da un luogo uscito dal gioco ({last}) il personaggio è in {at}, non davanti al portale della città ({main.Places.Altar})");
        }

        Stop(host, main);
    }

    private static async Task ASamplePlaceIsThereWithDebugCommands(Node host, PackedScene mainScene, List<string> failures)
    {
        var last = Main.BaseCampStart with { X = 404f, Z = 14f };
        var (main, _) = await Continue(host, mainScene, last, null, debugCommands: true);
        var play = (TestPlay)main.World.GetChild(0);
        if (play.Player.GlobalPosition.DistanceTo(PointOf(last)) > Tolerance || play.GetNode<StyleSamples>("StyleSamples").Level?.Name != StyleSamples.DungeonLevel)
        {
            failures.Add($"rientro: coi comandi di prova chi era nel dungeon campione è in {play.Player.GlobalPosition}, luogo {play.GetNode<StyleSamples>("StyleSamples").Level?.Name ?? "nessuno"}");
        }

        Stop(host, main);
    }

    private static async Task ADungeonProtectsForAWhile(Node host, PackedScene mainScene, List<string> failures)
    {
        var (main, _) = await Continue(host, mainScene, Main.BaseCampStart with { X = 6f }, null, dungeon: true);
        var play = (TestPlay)main.World.GetChild(0);
        var player = play.PlayerCombat.Combatant!;
        play.DummyHitsPlayer();
        var during = player.Health.Current;
        var seconds = main.Simulation!.Content.Parameters.Dungeon.ReturnProtectionSeconds;
        await host.ToSignal(host.GetTree().CreateTimer(seconds + 0.5), SceneTreeTimer.SignalName.Timeout);
        play.DummyHitsPlayer();
        if (during != player.Health.Max || player.Health.Current >= player.Health.Max)
        {
            failures.Add($"rientro: in un dungeon la vita è {during} dopo un colpo appena rientrati (attesa {player.Health.Max}) e {player.Health.Current} dopo un colpo a protezione finita (attesa di meno)");
        }

        Stop(host, main);
    }

    /// <summary>Avvia il gioco e fa «Continua» su una partita nuova col personaggio in <paramref name="last"/>, o su quella data.</summary>
    private static async Task<(Main Main, Guid CampaignId)> Continue(Node host, PackedScene mainScene, CharacterLocation? last, Guid? existing, bool dungeon = false, bool? debugCommands = null)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = debugCommands;
        if (dungeon)
        {
            main.Places = main.Places with { IsDungeon = _ => true };
        }

        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var campaignId = existing ?? Guid.NewGuid();
        if (last is not null)
        {
            var content = main.Simulation!.Content;
            var store = new CampaignStore(SaveLocation.OpenStorage(), content);
            var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova",
                content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, last);
            var created = CharacterCreation.Add(store.Create(campaignId, "Prova rientro", "test", DateTimeOffset.Now).Value, content, character);
            store.Save(created.Value, DateTimeOffset.Now);
        }

        main.ContinueCampaign(campaignId);
        await Physics(host);
        return (main, campaignId);
    }

    private static Vector3 PointOf(CharacterLocation place) => new(place.X, place.Y, place.Z);

    private static async Task Physics(Node host)
    {
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
