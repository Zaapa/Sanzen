using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del ritorno dal vuoto (SNZ-114), dalla scena principale coi dati veri, da soli. Il personaggio, nel campo base, con pozioni e monete,
/// livello ed esperienza, cade più in basso di <c>death.voidDepth</c> sotto il luogo: torna accanto al suo letto del campo base, fermo, a vita
/// piena, con tutto quello che aveva, e ci resta. Una pila a terra rimasta senza pavimento rinasce nel campo base, la stessa. Chi riapre una
/// partita salvata in un punto senza pavimento compare nel punto sicuro del campo base, e non cade. La parte a più processi è in
/// <c>CombatProbe</c> (test-combattimento).
/// </summary>
public static class FallCheck
{
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Coin = new("coin");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("vuoto: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            await WithMain(host, mainScene, main => Falls(host, main, failures));
            await WithMain(host, mainScene, main => SavedWithoutFloor(host, main, failures));
        }
        finally
        {
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task WithMain(Node host, PackedScene mainScene, Func<Main, Task> run)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await run(main);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
        }
    }

    private static async Task Falls(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"vuoto: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var depth = content.Parameters.Death.VoidDepth;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterId = Guid.NewGuid();
        var campaign = Saved(main, store, content, characterId, main.Places.BaseCamp);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 5);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero || play.GetNodeOrNull<MatchSync>("Match") is not { } match)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        var camp = main.PointOf(main.Places.BaseCamp);
        Expect(play.Player.GlobalPosition.DistanceTo(camp) < 1f && play.Places?.Current?.Level.Kind == LevelKind.BaseCamp,
            $"la partita non comincia nel campo base ({play.Player.GlobalPosition}, {play.Places?.Current?.Name})");

        // Cade sotto il luogo, ma non ancora oltre la soglia: finché non la passa non lo si tocca.
        var bed = main.PointOf(main.BedOf(characterId));
        var weapon = play.Play!.Carried!.Equipment.Weapon?.ItemId;
        var piles = play.Play.Carried.Inventory.Slots.Select(pile => pile?.ItemId).ToList();
        var spot = camp + new Vector3(3f, 0f, 3f);
        Expect(spot.DistanceTo(bed) > 0.6f, "la prova ha bisogno di partire lontano dal letto");
        play.Player.GlobalPosition = new Vector3(spot.X, -(depth - 5f), spot.Z);
        play.Player.Velocity = Vector3.Zero;
        await Physics(host, 2);
        Expect(play.Player.GlobalPosition.DistanceTo(bed) > 0.6f, $"torna al letto prima della soglia ({depth} m): è in {play.Player.GlobalPosition}");

        // Oltre la soglia: accanto al letto del campo base, fermo, e ci resta; tutto com'era.
        play.Player.GlobalPosition = new Vector3(spot.X, -(depth + 1f), spot.Z);
        play.Player.Velocity = new Vector3(0f, -30f, 0f);
        await Physics(host, 3);
        Expect(play.Player.GlobalPosition.DistanceTo(bed) < 0.6f && play.Places?.Current?.Level.Kind == LevelKind.BaseCamp,
            $"oltre la soglia non torna accanto al letto: è in {play.Player.GlobalPosition}, il letto in {bed}");
        await Physics(host, 60);
        Expect(play.Player.GlobalPosition.DistanceTo(bed) < 0.6f && play.Player.Velocity.Length() < 1f, $"dopo il ritorno non resta in piedi: {play.Player.GlobalPosition}, velocità {play.Player.Velocity}");
        Expect(!hero.Health.IsDead && hero.Health.Current == hero.Health.Max && !play.Player.IsDead, $"dopo il ritorno non ha la vita di prima ({hero.Health.Current}/{hero.Health.Max})");
        Expect(play.Play.Carried.Equipment.Weapon?.ItemId == weapon && play.Play.Carried.Inventory.Slots.Select(pile => pile?.ItemId).SequenceEqual(piles),
            "dopo il ritorno non ha quello che portava");
        var progress = main.Simulation.State.Progression.ProgressOf(characterId);
        Expect((progress.Level, progress.Experience) == (2, 130), $"dopo il ritorno livello {progress.Level} ed esperienza {progress.Experience} sono cambiati");
        var saved = store.Load(campaign.CampaignId);
        Expect(saved.IsSuccess && saved.Value.Characters.Single().Inventory.OfType<ItemStack>().Sum(stack => stack.Quantity) == 17
            && saved.Value.Characters.Single().Location.LocationId == main.BedOf(characterId).LocationId, "la partita salvata non dice il ritorno e le cose di prima");

        // Una pila a terra senza pavimento non si perde: rinasce nel campo base, la stessa.
        var pile = new ItemPile(Guid.NewGuid(), Potion, 3);
        var before = match.Entities.Count;
        var lost = match.SpawnEntity(GroundItem.Kind, new Vector3(-3000f, 4f, 0f), 0f, true, CharacterWire.PileToText(pile));
        Expect(lost > 0 && match.Entities.ContainsKey(lost) && !match.HasFloorUnder(match.Entities[lost].GlobalPosition), "la pila di prova non è rimasta senza pavimento");
        await Physics(host, 150);
        var items = match.Entities.Values.OfType<GroundItem>().ToList();
        Expect(!match.Entities.ContainsKey(lost) && match.Entities.Count == before + 1, $"la pila senza pavimento resta dov'è ({match.Entities.Count} entità, {before} prima)");
        Expect(items.Count(item => item.Pile == pile || (item.Pile?.ItemId == Potion && item.Pile.Quantity == 3)) == 1
            && items.First(item => item.Pile?.ItemId == Potion && item.Pile.Quantity == 3).GlobalPosition.DistanceTo(camp) < 3f,
            $"la pila non rinasce nel campo base: {string.Join("; ", items.Select(item => $"{item.Pile?.ItemId}×{item.Pile?.Quantity} in {item.GlobalPosition}"))}");
    }

    private static async Task SavedWithoutFloor(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"vuoto: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        // Un punto salvato senza pavimento: si ricomincia dal punto sicuro del campo base, e non si cade.
        var plan = main.Levels!.PlanOf(main.Places.BaseCamp.LocationId);
        var level = plan.Level;
        var hole = Enumerable.Range(0, level.Width).SelectMany(x => Enumerable.Range(0, level.Depth).Select(z => new CoreVector3(x + 0.5f, 0f, z + 0.5f)))
            .Cast<CoreVector3?>().FirstOrDefault(at => !LevelFloors.HasUnder(plan, at!.Value))
            ?? new CoreVector3(main.Places.BaseCamp.X + 4f, -0.9f, main.Places.BaseCamp.Z);
        var bare = new CharacterLocation(main.Places.BaseCamp.LocationId, hole.X, hole.Y, hole.Z);
        Expect(main.Places.Exists(bare) == false && main.Places.Exists(main.Places.BaseCamp), $"un punto senza pavimento ({bare}) vale come posto da cui ricominciare");
        var second = Saved(main, store, content, Guid.NewGuid(), bare);
        main.ContinueCampaign(second.CampaignId);
        await Physics(host, 5);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay again)
        {
            Expect(false, "riaprendo la partita col punto senza pavimento la scena di prova non si apre");
            return;
        }

        var wanted = main.PointOf(main.Places.BaseCamp);
        await Physics(host, 90);
        Expect(again.Player.GlobalPosition.DistanceTo(wanted) < 1f && again.Player.GlobalPosition.Y > -1f,
            $"riaprendo la partita senza pavimento sotto i piedi si compare in {again.Player.GlobalPosition}, e non nel punto sicuro {wanted}");
        Expect(main.Campaign!.Characters.Single().Location.LocationId == main.Places.BaseCamp.LocationId && main.Campaign.Characters.Single().Location != bare,
            $"la partita tiene ancora il punto senza pavimento ({main.Campaign.Characters.Single().Location})");
    }

    private static Campaign Saved(Main main, CampaignStore store, Sanzen.Core.Data.Registries.ContentDb content, Guid characterId, CharacterLocation at)
    {
        var characterClass = content.Classes.All.OrderBy(definition => definition.Id.Value, StringComparer.Ordinal).First();
        var created = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-114", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, at)).Value;
        var carried = created.Characters[0] with
        {
            Inventory = [new ItemStack(Guid.NewGuid(), Potion, 2), null, new ItemStack(Guid.NewGuid(), Coin, 15), .. Enumerable.Repeat<ItemStack?>(null, content.Parameters.Inventory.Slots - 3)],
            Level = 2,
            Experience = 130,
        };
        var campaign = created with { Characters = [carried] };
        store.Save(campaign, DateTimeOffset.Now);
        return campaign;
    }

    private static async Task Physics(Node host, int count)
    {
        for (var step = 0; step < count; step++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
