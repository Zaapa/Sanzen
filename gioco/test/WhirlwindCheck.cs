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
/// Livello 2 del turbine del guerriero (SNZ-299, docs/ABILITA_CLASSE.md §3), dalla scena principale e coi dati veri: da soli decide questo PC. Il
/// turbine è nel primo posto della classe, e R lo usa: costa la sua stamina, il guerriero mostra il suo gesto (la clip <c>whirlwind</c>, o il colpo
/// di sempre finché il modello non la ha), va a metà passo e lo scudo tenuto si abbassa e resta giù. I due colpi arrivano ai loro istanti, non
/// prima, al goblin entro il raggio e non a quello fuori; l'ultimo lo spinge via. Lo scatto lo interrompe: i colpi che restano non partono.
/// I goblin sono congelati, così stanno dove li mette la prova e non attaccano.
/// </summary>
public static class WhirlwindCheck
{
    private const string Tag = "[test-game] turbine:";
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);
    private static readonly StringName ShieldAction = "shield";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("turbine: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Whirl(host, main, failures);
        }
        finally
        {
            Input.ActionRelease(ShieldAction);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Whirl(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"turbine: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var warrior = content.Classes.All[0];
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-299", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, warrior.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        var combat = play.PlayerCombat;
        if (hero.Abilities.InSlot(0) is not { } whirlwind || content.Abilities.Get(whirlwind) is not { IsPulsed: true } ability || hero.Stamina is not { } pool
            || hero.Guard is not { } guard)
        {
            Expect(false, $"il guerriero non ha il turbine nel primo posto ({hero.Abilities.InSlot(0)}), o la stamina e lo scudo");
            return;
        }

        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f);
        hero.Protect(1000);
        await Physics(host, 4);

        // Un goblin a 2 m, dentro il cerchio, e uno a 6 m, fuori: congelati, stanno dove sono e non attaccano.
        var species = content.Species.All[0];
        var stage = species.Stages[0];
        var near = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(2f, 0f, 0f), Mathf.Pi);
        var far = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -6f), Mathf.Pi);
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

        // Lo scudo tenuto: alzato. Poi R.
        Input.ActionPress(ShieldAction);
        await Physics(host, (int)(0.4 * Engine.PhysicsTicksPerSecond));
        Expect(guard.IsRaised, "tenendo lo scudo non si alza");
        var (stamina, nearHealth, farHealth, uses) = (pool.Current, near.Combatant.Health.Current, far.Combatant.Health.Current, combat.AbilityUses);
        var nearFrom = Flat(near.GlobalPosition - play.Player.GlobalPosition);
        var pulsed = combat.Caster.Pulsed;
        Tap(Key.R);
        await Physics(host, 1);
        var motion = play.Player.Animator.Motion;
        var gesture = motion?.Has(ability.Gesture!) == true ? ability.Gesture : CharacterMotion.Attack;
        GD.Print($"{Tag} usato: stamina {stamina:0.#} -> {pool.Current:0.#}, gesto {motion?.Hit}, passo {combat.PaceShare:0.##}, scudo {guard.IsRaised}");
        Expect(combat.AbilityUses == uses + 1 && hero.Pulses.IsOn && pool.Current <= stamina - ability.StaminaCost + 1,
            $"R non usa il turbine (usi {combat.AbilityUses - uses}, in corso {hero.Pulses.IsOn}, stamina {stamina:0.#} -> {pool.Current:0.#})");
        Expect(motion?.Hit?.StartsWith(gesture!, StringComparison.Ordinal) == true, $"il gesto è {motion?.Hit}, non {gesture}");
        Expect(Math.Abs(combat.PaceShare - (float)ability.PaceShare) < 0.01f && combat.IsPulsing, $"durante il giro il passo è {combat.PaceShare:0.##}, non {ability.PaceShare:0.##}");
        Expect(!guard.IsRaised, "durante il giro lo scudo tenuto resta alzato");
        var strikes = combat.Strikes;
        Expect(combat.Attack() is { IsSuccess: false } && combat.Strikes == strikes && motion?.Hit?.StartsWith(gesture!, StringComparison.Ordinal) == true,
            $"durante il giro l'attacco normale parte ({combat.Strikes - strikes} colpi, gesto {motion?.Hit})");

        // Prima del primo colpo nessuno perde vita; dopo il primo il goblin vicino sì, dopo il secondo due volte, ed è spinto via.
        await Physics(host, (int)(ability.Pulses![0] * 0.6 * Engine.PhysicsTicksPerSecond));
        Expect(near.Combatant.Health.Current == nearHealth && combat.Caster.Pulsed.Pulses == pulsed.Pulses, "il primo colpo arriva prima del suo istante");
        await Physics(host, (int)(((ability.Pulses[0] + ability.Pulses[1]) / 2 - (ability.Pulses[0] * 0.6)) * Engine.PhysicsTicksPerSecond));
        var once = near.Combatant.Health.Current;
        Expect(!guard.IsRaised, "a metà giro lo scudo tenuto è alzato");
        await Physics(host, (int)((ability.DurationSeconds - ((ability.Pulses[0] + ability.Pulses[1]) / 2) + 0.3) * Engine.PhysicsTicksPerSecond));
        var lost = (First: nearHealth - once, Both: nearHealth - near.Combatant.Health.Current);
        var nearTo = Flat(near.GlobalPosition - play.Player.GlobalPosition);
        GD.Print($"{Tag} colpi {combat.Caster.Pulsed.Pulses - pulsed.Pulses}: il goblin vicino perde {lost.First} poi {lost.Both}, da {nearFrom.Length():0.00} m a {nearTo.Length():0.00} m; quello lontano {farHealth - far.Combatant.Health.Current}");
        Expect(combat.Caster.Pulsed.Pulses == pulsed.Pulses + 2 && lost.First > 0 && lost.Both == 2 * lost.First,
            $"i due colpi non arrivano uno per volta ({combat.Caster.Pulsed.Pulses - pulsed.Pulses} colpi, vita persa {lost.First} poi {lost.Both})");
        Expect(far.Combatant.Health.Current == farHealth, "il turbine colpisce il goblin fuori dal cerchio");
        Expect(near.KnockedBack == 1 && nearTo.Length() >= nearFrom.Length() + 0.7f, $"l'ultimo colpo non spinge via il goblin ({near.KnockedBack} spinte, da {nearFrom.Length():0.00} a {nearTo.Length():0.00} m)");
        Expect(!hero.Pulses.IsOn && !combat.IsPulsing && hero.Pulses.PaceShare == 1f, $"finito il giro il passo del giro resta ({hero.Pulses.PaceShare:0.##})");
        await Physics(host, 2);
        Expect(guard.IsRaised, "finito il giro lo scudo tenuto non torna su");
        Input.ActionRelease(ShieldAction);

        // Di nuovo, e subito lo scatto: i colpi non partono.
        hero.Abilities.CancelCooldown(whirlwind);
        pool.Refill();
        await Physics(host, 2);
        var (before, health) = (combat.Caster.Pulsed.Pulses, near.Combatant.Health.Current);
        Tap(Key.R);
        await Physics(host, 2);
        hero.Dodge(0.3);
        await Physics(host, (int)((ability.DurationSeconds + 0.2) * Engine.PhysicsTicksPerSecond));
        Expect(combat.AbilityUses == uses + 2 && combat.Caster.Pulsed.Pulses == before && near.Combatant.Health.Current == health,
            $"lo scatto non interrompe il giro ({combat.AbilityUses - uses} usi, {combat.Caster.Pulsed.Pulses - before} colpi, vita {health} -> {near.Combatant.Health.Current})");
        GD.Print($"{Tag} interrotto dallo scatto: {combat.Caster.Pulsed.Pulses - before} colpi");
    }

    private static Vector3 Flat(Vector3 vector) => vector with { Y = 0f };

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
