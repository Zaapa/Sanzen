using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Enemies;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 degli effetti delle abilità (SNZ-374, docs/ABILITA_CLASSE.md §2.5-§5, <c>asset/ELENCO.md</c> «Le abilità di classe»), da soli e coi dati
/// veri. Un goblin congelato ha il ghiaccio ai piedi e sul corpo, e sciolto il ghiaccio va in pezzi; in fiamme ha le fiammelle. Il turbine ha la sua
/// scia attorno al guerriero, col gesto. Il balzo resta a terra finché la clip si stacca (<c>liftSeconds</c>) e arriva quando tocca terra
/// (<c>durationSeconds</c>), e lì, non dove è partito, parte l'onda. Mostrare gli effetti per un secondo non crea memoria. I nodi si cercano per nome:
/// gli effetti stanno nei gruppi <c>Flames</c>, <c>Ice</c>, <c>Threads</c> e <c>Bursts</c> di <c>AbilityLooks</c>, i pezzi del ghiaccio in <c>Shards</c>.
/// Con <c>--solo=effetti-abilita</c> (strumenti/test-game -Solo) si lancia da sola.
/// </summary>
public static class AbilityLooksCheck
{
    /// <summary>Il nome della prova per <c>--solo</c>.</summary>
    public const string SoloName = "effetti-abilita";

    private const string Tag = "[test-game] effetti delle abilità:";
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("effetti delle abilità: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Looks(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    /// <summary>Quanti effetti del gruppo <paramref name="group"/> di <paramref name="looks"/> si vedono entro <paramref name="metres"/> in piano da <paramref name="at"/>.</summary>
    public static int Near(Node? looks, string group, Vector3 at, float metres)
    {
        var count = 0;
        if (looks?.GetNodeOrNull(group) is not { } shown)
        {
            return 0;
        }

        foreach (var child in shown.GetChildren())
        {
            if (child is Node3D { Visible: true } look && ((look.GlobalPosition - at) with { Y = 0f }).Length() <= metres)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Quanti effetti del gruppo <paramref name="group"/> di <paramref name="looks"/> si vedono.</summary>
    public static int Shown(Node? looks, string group) => Near(looks, group, Vector3.Zero, float.PositiveInfinity);

    private static async Task Looks(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"effetti delle abilità: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = UnlockedAbilities.Of(CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-374", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value, content);
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero
            || hero.Abilities.InSlot(0) is not { } whirlId || hero.Abilities.InSlot(1) is not { } leapId)
        {
            Expect(false, "con «Continua» la scena di prova non ha il guerriero con le sue due abilità");
            return;
        }

        var (whirl, leap) = (content.Abilities.Get(whirlId), content.Abilities.Get(leapId));
        var looks = play.GetNodeOrNull<Node3D>("AbilityLooks");
        Expect(looks is not null, "nella scena del luogo non c'è AbilityLooks, chi mostra gli effetti delle abilità");
        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f);
        hero.Protect(1000);
        await Physics(host, 4);

        // Il goblin, lontano dalla strada del balzo: congelato ha il ghiaccio, sciolto il ghiaccio va in pezzi.
        var species = content.Species.All[0];
        var stage = species.Stages[0];
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(5f, 0f, 0f), 0f);
        if (foe is null)
        {
            Expect(false, $"{species.Id} non nasce");
            return;
        }

        (foe.Patrol, foe.Tactics) = ([], null);
        await Physics(host, 2);
        Expect(Near(looks, "Ice", foe.GlobalPosition, 0.6f) == 0 && Near(looks, "Flames", foe.GlobalPosition, 0.6f) == 0, "il goblin libero ha già il ghiaccio o le fiammelle");
        foe.Combatant.Statuses.Freeze(1, content.Parameters.Status);
        await Physics(host, 3);
        var ice = Near(looks, "Ice", foe.GlobalPosition, 0.6f);
        Expect(ice == 1, $"il goblin congelato non ha il suo ghiaccio ({ice})");
        await WaitUntil(host, () => !foe.Combatant.Statuses.IsFrozen, 2);
        await Physics(host, 2);
        var shards = looks?.GetNodeOrNull<ShardSwarm>("Shards");
        var (melted, pieces) = (Near(looks, "Ice", foe.GlobalPosition, 0.6f), shards?.Count ?? 0);
        Expect(melted == 0 && pieces > 0, $"sciolto, il ghiaccio del goblin non va in pezzi (ghiaccio {melted}, pezzi {pieces})");

        // In fiamme: le fiammelle sul suo corpo, che lo seguono.
        foe.Combatant.Statuses.Burn(hero, 1, 2, 1, main.Simulation.Events.Publish);
        await Physics(host, 3);
        var flames = Near(looks, "Flames", foe.GlobalPosition, 0.6f);
        Expect(flames == 1, $"il goblin in fiamme non ha le sue fiammelle ({flames})");

        // Il turbine: la sua scia, attorno al guerriero, col gesto.
        Tap(Key.R);
        await Physics(host, 6);
        var trail = Near(looks, "Bursts", play.Player.GlobalPosition, 0.5f);
        Expect(trail == 1, $"il turbine ({whirl.GestureEffect}) non ha la sua scia attorno al guerriero ({trail})");

        // Mostrare gli effetti non crea memoria: il goblin in fiamme e la scia del turbine, per un secondo, il migliore di tre giri.
        var least = long.MaxValue;
        for (var round = 0; round < 3 && looks is not null; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 20; frame++)
            {
                looks._Process(1.0 / 60);
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Expect(least == 0, $"mostrare gli effetti alloca {least} byte in 20 fotogrammi");
        await WaitUntil(host, () => !hero.Pulses.IsOn, 2);
        await Physics(host, (int)(0.5 * Engine.PhysicsTicksPerSecond));
        Expect(Shown(looks, "Bursts") == 0, $"finito il turbine la sua scia resta ({Shown(looks, "Bursts")})");

        // Il balzo: a terra finché la clip si stacca, l'arrivo quando tocca terra, e lì l'onda.
        var from = play.Player.GlobalPosition;
        Tap(Key.F);
        await Physics(host, 1);
        var ticks = 1;
        var lift = (int)(leap.LiftSeconds * Engine.PhysicsTicksPerSecond) - 2;
        for (; ticks < lift; ticks++)
        {
            await Physics(host, 1);
        }

        var crouched = ((play.Player.GlobalPosition - from) with { Y = 0f }).Length() + Mathf.Abs(play.Player.GlobalPosition.Y - from.Y);
        Expect(play.Player.IsLeaping && crouched < 0.05f, $"a {ticks} passi, prima che la clip si stacchi ({leap.LiftSeconds} s), il guerriero si è già mosso di {crouched:0.00} m");
        while (play.Player.IsLeaping && ticks < Engine.PhysicsTicksPerSecond * 2)
        {
            await Physics(host, 1);
            ticks++;
        }

        var landed = ticks / (double)Engine.PhysicsTicksPerSecond;
        Expect(Math.Abs(landed - leap.DurationSeconds) <= 3.0 / Engine.PhysicsTicksPerSecond, $"il balzo arriva a {landed:0.000} s, la clip tocca terra a {leap.DurationSeconds} s");
        await Physics(host, 3);
        var at = play.Player.GlobalPosition;
        var (wave, behind) = (Near(looks, "Bursts", at, 1f), Near(looks, "Bursts", from, 1f));
        Expect(wave == 1 && behind == 0 && ((at - from) with { Y = 0f }).Length() > 3f, $"all'arrivo l'onda ({leap.LandingEffect}) non è dove tocca terra (lì {wave}, alla partenza {behind}, da {from} a {at})");
        GD.Print($"{Tag} ghiaccio {ice}, pezzi {pieces}, fiammelle {flames}, scia {trail}, {least} byte in 20 fotogrammi, balzo fermo {crouched:0.000} m e arrivo a {landed:0.000} s, onda {wave}");
        Damage(foe, main);
        await Physics(host, 10);
    }

    private static void Damage(Enemy foe, Main main) =>
        Core.Rules.Combat.Damage.Deal(foe.Combatant, foe.Combatant, foe.Combatant.Health.Current * 10, main.Simulation!.Events.Publish);

    private static void Tap(Key key)
    {
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
        }
    }

    private static async Task WaitUntil(Node host, Func<bool> condition, double seconds)
    {
        for (var frame = 0; frame < (int)(seconds * Engine.PhysicsTicksPerSecond) + 10 && !condition(); frame++)
        {
            await Physics(host, 1);
        }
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
