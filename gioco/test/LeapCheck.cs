using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Models;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Enemies;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del balzo del protettore da soli (SNZ-300, docs/ABILITA_CLASSE.md §2, D2), dalla scena principale e coi dati veri: decide questo PC. Il
/// balzo è nel secondo posto del guerriero, e F lo usa. Senza compagni nessuno scudo vuoto segna chi verrebbe scelto; il balzo costa la sua stamina, mostra
/// il suo gesto (la clip <c>leap_guard</c>, o il colpo di sempre finché il modello non la ha) e porta il guerriero ad arco di soloMetres in avanti, verso
/// la mira; in volo non si attacca. All'atterraggio il goblin entro il raggio è provocato dal guerriero, quello fuori no, e il guerriero protegge sé:
/// lo scudo è alzato da solo, senza tenere il comando, finché dura la protezione. I goblin sono congelati: stanno dove li mette la prova.
/// </summary>
public static class LeapCheck
{
    private const string Tag = "[test-game] balzo:";
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("balzo: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Leap(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Leap(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"balzo: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var warrior = content.Classes.All[0];
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = UnlockedAbilities.Of(CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-300", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, warrior.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value, content);
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        var combat = play.PlayerCombat;
        if (hero.Abilities.InSlot(1) is not { } leapId || content.Abilities.Get(leapId) is not { Targeting.IsLeap: true } ability || hero.Stamina is not { } pool
            || hero.Guard is not { } guard)
        {
            Expect(false, $"il guerriero non ha il balzo nel secondo posto ({hero.Abilities.InSlot(1)}), o la stamina e lo scudo");
            return;
        }

        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f);
        hero.Protect(1000);
        await Physics(host, 4);

        // Un goblin a 1,5 m dall'arrivo, dentro il raggio della provocazione, e uno alle spalle, fuori: congelati, stanno dove sono e non attaccano.
        var landing = Start + new Vector3(0f, 0f, -(float)ability.Targeting.SoloMetres);
        var species = content.Species.All[0];
        var stage = species.Stages[0];
        var near = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), landing + new Vector3(1.5f, 0f, 0f), 0f);
        var far = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, 5f), 0f);
        if (near is null || far is null)
        {
            Expect(false, $"{species.Id} non nasce");
            return;
        }

        foreach (var foe in new[] { near, far })
        {
            (foe.Patrol, foe.Tactics) = ([], null);
            foe.Combatant.Statuses.Freeze(30, content.Parameters.Status);
        }

        await Physics(host, 4);
        play.Shelters?.Refresh();
        Expect(play.Shelters is { Chosen: null, Preview: null }, $"da soli lo scudo vuoto segna un compagno ({play.Shelters?.Chosen})");

        var (stamina, uses, from) = (pool.Current, combat.AbilityUses, play.Player.GlobalPosition);
        Tap(Key.F);
        await Physics(host, 1);
        var motion = play.Player.Animator.Motion;
        var gesture = motion?.Has(ability.Gesture!) == true ? ability.Gesture : CharacterMotion.Attack;
        Expect(combat.AbilityUses == uses + 1 && play.Player.IsLeaping && pool.Current <= stamina - ability.StaminaCost + 1,
            $"F non usa il balzo (usi {combat.AbilityUses - uses}, in volo {play.Player.IsLeaping}, stamina {stamina:0.#} -> {pool.Current:0.#})");
        Expect(motion?.Hit?.StartsWith(gesture!, StringComparison.Ordinal) == true, $"il gesto è {motion?.Hit}, non {gesture}");
        var strikes = combat.Strikes;
        Expect(combat.Attack() is not { IsSuccess: true } && combat.Strikes == strikes, "in volo l'attacco normale parte");
        await Physics(host, (int)((ability.LiftSeconds + (ability.FlightSeconds * 0.5)) * Engine.PhysicsTicksPerSecond)); // a metà del volo, dopo il distacco (SNZ-374)
        var high = play.Player.GlobalPosition.Y - from.Y;

        var flown = 0;
        while (play.Player.IsLeaping && flown++ < Engine.PhysicsTicksPerSecond * 2)
        {
            await Physics(host, 1);
        }

        await Physics(host, 3);
        var at = play.Player.GlobalPosition;
        var moved = (at - from) with { Y = 0f };
        GD.Print($"{Tag} da {from} a {at} ({moved.Length():0.00} m, a metà {high:0.00} m su), stamina {stamina:0.#} -> {pool.Current:0.#}, gesto {motion?.Hit}");
        Expect(!play.Player.IsLeaping && Mathf.Abs(moved.Length() - (float)ability.Targeting.SoloMetres) < 0.8f && moved.Z < 0f,
            $"il balzo da soli non porta {ability.Targeting.SoloMetres} m in avanti ({from} -> {at})");
        Expect(high > 0.3f, $"il balzo non è ad arco (a metà {high:0.00} m su)");

        // All'atterraggio: il goblin vicino provocato, quello lontano no; lo scudo alzato da solo.
        Expect(near.Combatant.Statuses.IsTaunted && near.Combatant.Statuses.TauntedBy == hero.Id, "il goblin vicino all'arrivo non è provocato dal guerriero");
        Expect(!far.Combatant.Statuses.IsTaunted, "il goblin lontano dall'arrivo è provocato");
        Expect(hero.IsWarding && guard.IsRaised && combat.IsGuarding, $"atterrato, il guerriero non protegge sé con lo scudo alzato da solo (protegge {hero.IsWarding}, scudo {guard.IsRaised})");
        Expect(combat.PaceShare < 0.99f, $"con lo scudo alzato da solo il passo è {combat.PaceShare:0.##}");
        await Physics(host, (int)((4 + 0.3) * Engine.PhysicsTicksPerSecond));
        Expect(!hero.IsWarding && !guard.IsRaised, $"finita la protezione lo scudo resta alzato (protegge {hero.IsWarding}, scudo {guard.IsRaised})");
        GD.Print($"{Tag} provocato {near.Combatant.Statuses.TauntedBy == hero.Id}, lontano {far.Combatant.Statuses.IsTaunted}, scudo giù dopo la protezione {!guard.IsRaised}");
    }

    private static void Tap(Key key)
    {
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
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
