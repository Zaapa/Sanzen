using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della morte (SNZ-42), dalla scena principale coi dati veri e i comandi di prova, da soli: il personaggio, con pozioni, monete e
/// un'arma indosso, va nella stanza del dungeon di prova (F6) e un nemico lo uccide. La stanza sta nella scena di prova (luogo <c>test_play</c>, che
/// non è un dungeon): per le regole della morte è la regione. Resta il corpo, dov'è caduto, con tutto ciò che aveva; la partita salvata lo dice,
/// col personaggio vuoto, livello ed esperienza com'erano, e già al letto (chi esce da morto rientra rinato). Prima del tempo del parametro resta
/// morto; dopo rinasce a vita piena accanto a un letto del campo base, vuoto, e ci resta in piedi. La stanza resta com'è, col nemico vivo e il
/// corpo. Il corpo non si vede finché il personaggio è lì a terra, poi sì; dopo i giorni del parametro sparisce, anche dalla partita salvata,
/// come fuori dal dungeon. Che nel dungeon il corpo resti lo prova il livello 1 (<c>CorpsesTests</c>): un dungeon vero non c'è ancora (SNZ-41).
/// </summary>
public static class DeathCheck
{
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Coin = new("coin");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("morte: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await DieInTheDungeon(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task DieInTheDungeon(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"morte: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterClass = content.Classes.All.Where(definition => CombatCheck.IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).First();
        var weapon = content.Items.All.First(item => item.Kind == ItemKind.Weapon && item.ClassTags.All(characterClass.Tags.Contains));
        var characterId = Guid.NewGuid();
        var created = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-42", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 3f))).Value;
        var carried = created.Characters[0] with
        {
            Inventory = [new ItemStack(Guid.NewGuid(), Potion, 2), null, new ItemStack(Guid.NewGuid(), Coin, 15), .. Enumerable.Repeat<ItemStack?>(null, content.Parameters.Inventory.Slots - 3)],
            Equipment = new CampaignEquipment(new ItemStack(Guid.NewGuid(), weapon.Id, 1), null),
            Level = 2,
            Experience = 130,
        };
        var campaign = created with { Characters = [carried] };
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        // Nella stanza del dungeon di prova (per la morte, regione), con un nemico che lo uccide.
        var samples = play.GetNode<StyleSamples>("StyleSamples");
        samples.Go(dungeon: true);
        await Physics(host, 5);
        var room = samples.Shown;
        Expect(room?.Name == "SampleDungeon", $"F6 non apre il dungeon di prova ({room?.Name})");
        var deathAt = play.Player.GlobalPosition;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First();
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), deathAt + new Vector3(0f, 0f, -3f), 0f);
        await Physics(host, 2);
        if (foe is null)
        {
            Expect(false, "il nemico non nasce nel dungeon di prova");
            return;
        }

        foe.Patrol = [];
        var bed = main.BedOf(characterId);
        Expect(bed.LocationId != "test_play" && main.PointOf(bed).DistanceTo(play.Player.GlobalPosition) > 100f, $"il letto ({bed}) non è del campo base");
        Damage.Deal(foe.Combatant, hero, hero.Health.Max * 10, main.Simulation.Events.Publish);
        await Physics(host, 3);

        // Morto: il corpo dov'è caduto, ma finché lui è lì a terra non si vede; addosso niente; la partita salvata lo dice.
        var corpses = Corpses(play);
        Expect(hero.Health.IsDead && play.Player.IsDead, $"a vita zero non muore ({hero.Health.Current})");
        Expect(corpses.Count == 1 && corpses[0].GlobalPosition.DistanceTo(deathAt) < 1f && corpses[0].Look.CharacterId == characterId,
            $"nessun corpo dove è caduto ({corpses.Count} corpi, a {string.Join(", ", corpses.Select(corpse => corpse.GlobalPosition.DistanceTo(deathAt)))} m)");
        Expect(corpses.All(corpse => !corpse.Visible), "il corpo si vede mentre il personaggio è ancora a terra");
        var inMemory = play.Play!.Carried!;
        Expect(inMemory.Inventory.Slots.All(pile => pile is null) && inMemory.Equipment.Weapon is null, "da morto ha ancora qualcosa addosso");
        var saved = store.Load(campaign.CampaignId);
        if (!saved.IsSuccess)
        {
            Expect(false, $"la partita salvata non si rilegge: {string.Join("; ", saved.Errors)}");
            return;
        }

        var dead = saved.Value.Characters.Single();
        var corpse = Sanzen.Core.Save.Corpses.Of(saved.Value).SingleOrDefault();
        Expect(dead.Inventory.All(stack => stack is null) && dead.Equipment == CampaignEquipment.Empty && (dead.Level, dead.Experience) == (2, 130),
            $"salvato da morto: inventario {dead.Inventory.Count(stack => stack is not null)} pile, arma {dead.Equipment.Weapon?.ItemId}, livello {dead.Level}, esperienza {dead.Experience}");
        Expect(corpse is not null && corpse.Items.Select(stack => stack.ItemInstanceId).Order().SequenceEqual(carried.Inventory.OfType<ItemStack>().Append(carried.Equipment.Weapon!).Select(stack => stack.ItemInstanceId).Order()),
            $"il corpo salvato non porta pozioni, monete e arma: {string.Join(", ", corpse?.Items.Select(stack => $"{stack.ItemId}×{stack.Quantity}") ?? [])}");
        Expect(dead.Location == bed, $"chi esce da morto non rientra al letto: salvato in {dead.Location}");

        // Prima del tempo del parametro resta morto; poi rinasce al letto, a vita piena e vuoto, e ci resta in piedi.
        var seconds = content.Parameters.Death.RespawnSeconds;
        main.Simulation.Tick(new SimTick(0, seconds - 0.5));
        await Physics(host, 2);
        Expect(hero.Health.IsDead, "rinasce prima del tempo del parametro");
        main.Simulation.Tick(new SimTick(0, 1));
        await Physics(host, 90);
        var spot = main.PointOf(bed);
        Expect(!hero.Health.IsDead && hero.Health.Current == hero.Health.Max && !play.Player.IsDead, $"dopo il tempo non rinasce a vita piena ({hero.Health.Current}/{hero.Health.Max})");
        Expect(play.Player.GlobalPosition.DistanceTo(spot) < 0.6f && play.Places?.Current?.Level.Kind == LevelKind.BaseCamp,
            $"non rinasce accanto al letto: è in {play.Player.GlobalPosition}, il letto in {spot}, luogo {play.Places?.Current?.Name}");
        Expect(inMemory.Inventory.Slots.All(pile => pile is null) && inMemory.Equipment.Weapon is null, "rinato, ha qualcosa addosso");
        var progress = main.Simulation.State.Progression.ProgressOf(characterId);
        Expect((progress.Level, progress.Experience) == (2, 130), $"rinato, livello {progress.Level} ed esperienza {progress.Experience} cambiati");

        // La stanza resta com'è, col nemico vivo e il corpo, che adesso si vede.
        corpses = Corpses(play);
        Expect(GodotObject.IsInstanceValid(room) && room!.IsInsideTree() && samples.Shown == room, "il dungeon di prova non c'è più");
        Expect(GodotObject.IsInstanceValid(foe) && foe.IsInsideTree() && !foe.Combatant.Health.IsDead, "il nemico del dungeon non c'è più");
        Expect(corpses.Count == 1 && corpses[0].Visible && corpses[0].GlobalPosition.DistanceTo(deathAt) < 1f, $"rinato, il corpo non resta nel dungeon o non si vede ({corpses.Count})");

        // Dopo i giorni del parametro, il corpo sparisce, anche dalla partita salvata.
        var calendar = main.Simulation.State.Calendar;
        var days = content.Parameters.Death.CorpseDays;
        calendar.Advance(((days - 1) * GameCalendar.MinutesPerDay) + 1, main.Simulation.Events.Publish);
        await Physics(host, 2);
        Expect(Corpses(play).Count == 1, $"il corpo sparisce prima di {days} giorni");
        calendar.Advance(GameCalendar.MinutesPerDay, main.Simulation.Events.Publish);
        await Physics(host, 2);
        var after = store.Load(campaign.CampaignId);
        Expect(Corpses(play).Count == 0 && after.IsSuccess && Sanzen.Core.Save.Corpses.Of(after.Value).Count == 0,
            $"dopo {days} giorni il corpo resta ({Corpses(play).Count} nel mondo, {(after.IsSuccess ? Sanzen.Core.Save.Corpses.Of(after.Value).Count : -1)} salvati)");
    }

    private static List<Corpse> Corpses(TestPlay play) => [.. play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<Corpse>()];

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
