using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della stamina degli attacchi (SNZ-246), dalla scena principale coi dati veri. Con la classe che colpisce da vicino si tiene premuto
/// <c>attack</c> finché la stamina finisce: la sequenza si ferma da sola, la barra è vuota e spenta, un clic non colpisce; quando la barra è tornata
/// piena un clic colpisce di nuovo. Con la classe che tira si tirano frecce di fila finché le regole non dicono <c>combat_out_of_stamina</c>, e la
/// barra si vede anche per lei. Da soli decide l'ospite, cioè questo PC. Nessuna classe scritta qui: si scelgono dalla forma dell'attacco base.
/// </summary>
public static class StaminaCheck
{
    private const string AttackAction = "attack";
    private const string SpentVariation = "HudStaminaBarSpent";
    private const string OutOfStamina = "combat_out_of_stamina";
    private const double MostSeconds = 30;
    private const int MostShots = 60;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("stamina: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        foreach (var melee in new[] { true, false })
        {
            DeleteDirectory(campaigns);
            var main = mainScene.Instantiate<Main>();
            main.DebugCommandsOverride = true;
            host.AddChild(main);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            try
            {
                if (await Enter(host, main, melee, failures) is { } play)
                {
                    await (melee ? Strike(host, play, failures) : Shoot(host, play, failures));
                }
            }
            finally
            {
                Attack(pressed: false);
                host.RemoveChild(main);
                main.Free();
                DeleteDirectory(campaigns);
            }
        }

        return failures;
    }

    private static async Task<TestPlay?> Enter(Node host, Main main, bool melee, List<string> failures)
    {
        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.FirstOrDefault(definition => melee ? CombatCheck.IsMelee(content, definition) : Shoots(content, definition));
        if (characterClass is null)
        {
            failures.Add($"stamina: nei dati nessuna classe {(melee ? "colpisce da vicino" : "tira")}");
            return null;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-246", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is null || play.Dummy is not { } dummy)
        {
            failures.Add("stamina: con «Continua» la scena di prova non ha il personaggio che combatte o il nemico di prova");
            return null;
        }

        // Lontano dal nemico di prova, girati dall'altra parte: i colpi vanno a vuoto, e costano lo stesso.
        play.Player.PutBack(dummy.GlobalPosition + new Vector3(0f, 0f, 10f));
        play.Camera.SetLook(Mathf.Pi, 0f);
        await Physics(host, 6);
        var bar = play.Hud.StaminaBar;
        if (!bar.Visible || bar.Value < bar.MaxValue)
        {
            failures.Add($"stamina ({characterClass.Id}): all'inizio la barra si vede {bar.Visible}, a {bar.Value} di {bar.MaxValue}: attesa visibile e piena");
        }

        return play;
    }

    // Da vicino: tenendo premuto finché la stamina finisce.
    private static async Task Strike(Node host, TestPlay play, List<string> failures)
    {
        var combat = play.PlayerCombat;
        var bar = play.Hud.StaminaBar;
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"stamina (colpi): {failure}");
            }
        }

        var steps = (int)Math.Ceiling(MostSeconds * Engine.PhysicsTicksPerSecond);
        var lowest = bar.Value;
        Attack(pressed: true);
        var step = 0;
        for (; step < steps && (step < 2 || combat.IsHoldingAttack); step++)
        {
            await Physics(host, 1);
            lowest = Math.Min(lowest, bar.Value);
        }

        var strikes = combat.Strikes;
        GD.Print($"[test-game] stamina: tenendo premuto {strikes} colpi in {step / (double)Engine.PhysicsTicksPerSecond:0.#} s, poi la sequenza si ferma ({!combat.IsHoldingAttack}), la barra scende a {lowest}");
        Expect(!combat.IsHoldingAttack && step < steps,
            $"tenendo premuto per {step / (double)Engine.PhysicsTicksPerSecond:0.#} s la sequenza è ancora accesa ({combat.IsHoldingAttack}) dopo {strikes} colpi: attesa ferma quando la stamina finisce");
        Expect(lowest <= 0 && bar.ThemeTypeVariation == SpentVariation,
            $"a stamina finita la barra scende al più a {lowest} e ha l'aspetto «{bar.ThemeTypeVariation}»: attese vuota e «{SpentVariation}»");

        // Col tasto ancora tenuto non parte niente; rilasciato, un clic non colpisce.
        await Seconds(host, 1);
        Attack(pressed: false);
        await Physics(host, 2);
        Attack(pressed: true);
        await Physics(host, 2);
        Attack(pressed: false);
        await Physics(host, 2);
        Expect(combat.Strikes == strikes, $"a stamina finita partono ancora {combat.Strikes - strikes} colpi (attesi 0)");

        // Quando la barra è tornata piena si colpisce di nuovo.
        await Until(host, () => bar.Value >= bar.MaxValue, MostSeconds);
        Expect(bar.Value >= bar.MaxValue && bar.ThemeTypeVariation != SpentVariation,
            $"dopo l'attesa la barra è a {bar.Value} di {bar.MaxValue} con l'aspetto «{bar.ThemeTypeVariation}»: attese piena e accesa");
        var full = bar.Value;
        Attack(pressed: true);
        await Physics(host, 2);
        Attack(pressed: false);
        await Physics(host, 2);
        Expect(combat.Strikes == strikes + 1 && bar.Value < full, $"a barra piena un clic dà {combat.Strikes - strikes} colpi (atteso 1) e la barra va da {full} a {bar.Value}");
    }

    // Da lontano: frecce di fila finché le regole non le rifiutano.
    private static async Task Shoot(Node host, TestPlay play, List<string> failures)
    {
        var combat = play.PlayerCombat;
        var bar = play.Hud.StaminaBar;
        var full = bar.Value;
        var lowest = full;
        async Task Watch(int frames)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                await Physics(host, 1);
                lowest = Math.Min(lowest, bar.Value);
            }
        }

        var shots = 0;
        string? refused = null;
        for (var shot = 0; shot < MostShots && refused is null; shot++)
        {
            Attack(pressed: true);
            await Watch(4);
            Attack(pressed: false);
            await Watch(2);
            if (combat.LastShot is { IsSuccess: true })
            {
                shots++;
            }
            else if (combat.LastShot is { } last)
            {
                refused = last.Errors[0].Code;
            }

            await Watch((int)Math.Ceiling(0.3 * Engine.PhysicsTicksPerSecond));
        }

        GD.Print($"[test-game] stamina: {shots} frecce di fila, poi il rifiuto «{refused}», la barra scende a {lowest} di {full}");
        if (refused != OutOfStamina || shots == 0)
        {
            failures.Add($"stamina (frecce): {shots} frecce di fila, poi il rifiuto «{refused}»: atteso «{OutOfStamina}» dopo almeno una freccia, entro {MostShots}");
        }

        if (lowest > 0 || bar.ThemeTypeVariation != SpentVariation || full <= 0)
        {
            failures.Add($"stamina (frecce): la barra va da {full} al più a {lowest}, al rifiuto con l'aspetto «{bar.ThemeTypeVariation}»: attese vuota e «{SpentVariation}»");
        }
    }

    private static bool Shoots(ContentDb content, ClassDef definition) =>
        definition.BasicAttack is AbilityId attack && content.Abilities.Get(attack).Targeting.Projectile is not null;

    // Il tasto d'attacco come lo preme chi gioca: l'evento arriva al gioco, e lo stato dell'azione resta finché non lo si rilascia.
    private static void Attack(bool pressed)
    {
        Input.ParseInputEvent(new InputEventAction { Action = AttackAction, Pressed = pressed, Strength = pressed ? 1f : 0f });
        Input.FlushBufferedEvents();
    }

    private static async Task Until(Node host, Func<bool> done, double seconds)
    {
        var steps = (int)Math.Ceiling(seconds * Engine.PhysicsTicksPerSecond);
        for (var step = 0; step < steps && !done(); step++)
        {
            await Physics(host, 1);
        }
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
