using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dell'attacco tenuto premuto (SNZ-221), dalla scena principale coi dati veri: un personaggio della classe con lo scudo (quella con
/// <c>guard</c> in <c>classi.json</c>) davanti al nemico di prova. Tenendo premuto <c>attack</c> i colpi proseguono da soli, uno ogni
/// <c>combat.heldAttackSeconds</c>; rilasciando non ne parte più nessuno; un clic è un colpo solo; alzando lo scudo o scattando la sequenza si
/// ferma, e non riprende finché non si ripreme. I colpi si contano da <see cref="Gameplay.PlayerCombat.Strikes"/>. Nessuna classe scritta qui.
/// </summary>
public static class HeldAttackCheck
{
    private const string AttackAction = "attack";
    private const string ShieldAction = "shield";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("attacco tenuto: la prova non ha la cartella di prova");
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
            await Fight(host, main, failures);
        }
        finally
        {
            Attack(pressed: false);
            Input.ActionRelease(ShieldAction);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"attacco tenuto: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.FirstOrDefault(definition => definition.Guard is not null && CombatCheck.IsMelee(content, definition));
        if (characterClass is null)
        {
            Expect(false, "nei dati nessuna classe che colpisce da vicino ha lo scudo (guard)");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-221", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is null || play.Dummy is not { } dummy)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte o il nemico di prova");
            return;
        }

        var combat = play.PlayerCombat;
        var rhythm = content.Parameters.Combat.HeldAttackSeconds;
        play.Player.PutBack(dummy.GlobalPosition + new Vector3(0f, 0f, 1.2f));
        play.Camera.SetLook(0f, 0f);
        await Physics(host, 6);

        // Tenuto: un colpo subito, poi uno a ogni ritmo.
        var before = combat.Strikes;
        Attack(pressed: true);
        await Seconds(host, (rhythm * 3) + 0.1);
        var held = combat.Strikes - before;
        Expect(held is 4 && combat.IsHoldingAttack, $"tenendo premuto per {(rhythm * 3) + 0.1:0.##} s partono {held} colpi (attesi 4, uno ogni {rhythm} s), sequenza accesa {combat.IsHoldingAttack}");

        // Rilasciato: il colpo in corso finisce, e non ne parte un altro.
        Attack(pressed: false);
        var released = combat.Strikes;
        await Seconds(host, rhythm * 3);
        Expect(combat.Strikes == released && !combat.IsHoldingAttack, $"rilasciando partono ancora {combat.Strikes - released} colpi (attesi 0), sequenza accesa {combat.IsHoldingAttack}");

        // Un clic: un colpo solo.
        before = combat.Strikes;
        Attack(pressed: true);
        await Physics(host, 2);
        Attack(pressed: false);
        await Seconds(host, rhythm * 3);
        Expect(combat.Strikes - before == 1, $"un clic dà {combat.Strikes - before} colpi (atteso 1)");

        // Lo scudo alzato ferma la sequenza; abbassato, col tasto ancora tenuto, non riprende.
        before = combat.Strikes;
        Attack(pressed: true);
        await Physics(host, 2);
        Input.ActionPress(ShieldAction);
        await Seconds(host, rhythm * 2);
        var guarded = combat.Strikes - before;
        var stopped = !combat.IsHoldingAttack;
        Input.ActionRelease(ShieldAction);
        await Seconds(host, rhythm * 2);
        Attack(pressed: false);
        Expect(guarded == 1 && stopped && combat.Strikes - before == 1,
            $"alzando lo scudo col tasto tenuto: {guarded} colpi con lo scudo (atteso 1), sequenza ferma {stopped}, {combat.Strikes - before} dopo averlo abbassato (atteso 1)");
        await Seconds(host, rhythm);

        // Lo scatto ferma la sequenza.
        play.Player.PutBack(dummy.GlobalPosition + new Vector3(0f, 0f, 1.2f));
        await Physics(host, 2);
        before = combat.Strikes;
        Attack(pressed: true);
        await Physics(host, 2);
        play.Player.AskDash();
        await Physics(host, 2);
        var dashed = play.Player.IsDashing;
        await Seconds(host, rhythm * 3);
        Attack(pressed: false);
        Expect(dashed && combat.Strikes - before == 1 && !combat.IsHoldingAttack,
            $"scattando ({dashed}) col tasto tenuto partono {combat.Strikes - before} colpi (atteso 1), sequenza accesa {combat.IsHoldingAttack}");
    }

    // Il tasto d'attacco come lo preme chi gioca: l'evento arriva al gioco, e lo stato dell'azione resta finché non lo si rilascia.
    private static void Attack(bool pressed)
    {
        Input.ParseInputEvent(new InputEventAction { Action = AttackAction, Pressed = pressed, Strength = pressed ? 1f : 0f });
        Input.FlushBufferedEvents();
    }

    private static Task Seconds(Node host, double seconds) => Physics(host, (int)Math.Ceiling(seconds * Engine.PhysicsTicksPerSecond));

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
