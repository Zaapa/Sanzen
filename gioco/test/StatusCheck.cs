using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Enemies;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 degli stati sul combattente (SNZ-298), dalla scena principale; da soli decide questo PC. Le abilità che li mettono arrivano con le loro card:
/// qui li mette la prova, con le regole di Sanzen.Core. Un goblin congelato che ha visto il personaggio non si muove e non attacca, e i suoi pensieri
/// restano; sciolto, è temprato e una seconda freccia lo rallenta soltanto: insegue, ma più piano. In fiamme prende un colpo al secondo, col numero della
/// bruciatura; il colpo preso al posto del personaggio da chi lo protegge mostra sopra di lui la parola «Protetto». I due tipi stanno nel tema.
/// </summary>
public static class StatusCheck
{
    private const string Tag = "[test-game] stati:";
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("stati: la prova non ha la cartella di prova");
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
            await Statuses(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Statuses(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"stati: {failure}");
            }
        }

        var theme = ThemeDB.GetProjectTheme();
        Expect(theme.HasColor("font_color", "DamageBurnLabel") && theme.HasColor("font_color", "DamageCoveredLabel"),
            "il tema «Forgia» non ha i tipi DamageBurnLabel e DamageCoveredLabel");

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-298", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f); // verso −Z, dove nasce il goblin
        hero.Protect(1000);
        await Physics(host, 2);

        var status = content.Parameters.Status;
        var species = content.Species.All[0];
        var stage = species.Stages[0];
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -7f), Mathf.Pi);
        if (foe is null)
        {
            Expect(false, $"{species.Id} non nasce");
            return;
        }

        (foe.Patrol, foe.Tactics) = ([], null);

        // Congelato prima che lo veda: lo vede, lo vuole inseguire, ma resta fermo e non attacca.
        Expect(foe.Combatant.Statuses.Freeze(3, status) == FreezeOutcome.Frozen, "la freccia di ghiaccio non lo congela");
        var (at, gestures) = (foe.GlobalPosition, foe.Gestures);
        await Physics(host, (int)(1.5 * Engine.PhysicsTicksPerSecond));
        var still = ((foe.GlobalPosition - at) with { Y = 0f }).Length();
        GD.Print($"{Tag} congelato: si sposta di {still:0.000} m in 1,5 s, {foe.Memory.Mode}, gesti {foe.Gestures - gestures}");
        Expect(still < 0.05f && foe.Gestures == gestures && !foe.IsWindingUp, $"congelato si muove o attacca ({still:0.000} m, {foe.Gestures - gestures} gesti)");
        Expect(foe.Memory.Mode == AiMode.Chase, $"congelato non pensa più: non insegue chi ha visto ({foe.Memory.Mode})");

        // Sciolto: temprato, e una seconda freccia lo rallenta soltanto.
        await WaitUntil(host, () => !foe.Combatant.Statuses.IsFrozen, 3);
        Expect(foe.Combatant.Statuses.IsTempered, "sciolto, non è temprato");
        Expect(foe.Combatant.Statuses.Freeze(3, status) == FreezeOutcome.Slowed, "temprato, la seconda freccia non lo rallenta soltanto");
        var fastest = 0f;
        for (var frame = 0; frame < (int)(0.5 * Engine.PhysicsTicksPerSecond); frame++)
        {
            await Physics(host, 1);
            fastest = Math.Max(fastest, (foe.Velocity with { Y = 0f }).Length());
        }

        var slowed = stage.BaseStats.MoveSpeed * (1 - status.TemperedSlow);
        GD.Print($"{Tag} rallentato: al più {fastest:0.00} m/s (il passo pieno {stage.BaseStats.MoveSpeed:0.00}, rallentato {slowed:0.00})");
        Expect(fastest > 0.5f && fastest <= slowed + 0.05, $"rallentato non insegue più piano (al più {fastest:0.00} m/s, rallentato {slowed:0.00})");

        // In fiamme: un colpo al secondo, col numero della bruciatura.
        DamageNumbersCheck.Clear(play);
        var health = foe.Combatant.Health.Current;
        Expect(foe.Combatant.Statuses.Burn(hero, 2, 2, 1, main.Simulation.Events.Publish), "la freccia di fuoco non lo mette in fiamme");
        failures.AddRange(await DamageNumbersCheck.One(host, play, foe.Combatant.Id, DamageNumberKind.Burn, "2", "il goblin brucia"));
        await WaitUntil(host, () => !foe.Combatant.Statuses.IsBurning, 3);
        Expect(foe.Combatant.Health.Current == health - 4, $"in fiamme per 2 s non perde 2 punti al secondo ({health} -> {foe.Combatant.Health.Current})");

        // Il colpo preso al posto del personaggio da chi lo protegge.
        DamageNumbersCheck.Clear(play);
        hero.Statuses.Shelter(foe.Combatant, 4);
        Damage.Covered(foe.Combatant, hero, main.Simulation.Events.Publish);
        failures.AddRange(await DamageNumbersCheck.One(host, play, hero.Id, DamageNumberKind.Covered, play.Tr(DamageNumbers.CoveredKey), "protetto da un compagno"));
        Expect(play.Tr(DamageNumbers.CoveredKey) == "Protetto", $"la parola del colpo preso da chi protegge è «{play.Tr(DamageNumbers.CoveredKey)}»");
        Expect(hero.Health.Current == hero.Health.Max, "il colpo preso da chi protegge gli toglie vita");
        Damage.Deal(hero, foe.Combatant, foe.Combatant.Health.Current * 10, main.Simulation.Events.Publish);
        await Physics(host, 10);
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
