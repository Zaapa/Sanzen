using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Enemies;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della parata con lo scudo (SNZ-190), dalla scena principale coi dati veri: un personaggio della classe che para (quella con
/// <c>guard</c> in <c>classi.json</c>), contro ogni stadio di <c>specie.json</c> che gli compare davanti. Premendo il comando <c>shield</c> poco
/// prima del colpo è una parata perfetta: nessun danno, il nemico barcolla e lo mostra, lo scudo fa il suo gesto, e il contrattacco subito dopo
/// fa il danno moltiplicato della classe. Tenendo lo scudo alzato da prima il colpo da davanti toglie solo ciò che resta dopo la riduzione, la
/// resistenza scende e si va all'andatura della classe; girato di spalle, lo scudo non para. Nessuna specie né classe scritta qui.
/// </summary>
public static class ShieldCheck
{
    private const string ShieldAction = "shield";
    private const int MostFrames = 600;
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("scudo: la prova non ha la cartella di prova");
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
                failures.Add($"scudo: {failure}");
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
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-190", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { Guard: { } guard } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio con lo scudo");
            return;
        }

        var parry = guard.Definition;
        foreach (var species in content.Species.All)
        {
            // Il boss no (SNZ-40): non ha «attack», ha le sue mosse; lo scudo contro la Giravolta lo prova BossCheck.
            foreach (var stage in species.Stages.Where(stage => stage.Boss is null))
            {
                var name = $"{species.Id}/{stage.Id}";
                play.Player.PutBack(Start);
                await Look(host, play, 0f);
                var enemy = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -1.5f), Mathf.Pi);
                if (enemy is null)
                {
                    Expect(false, $"{name} non nasce");
                    continue;
                }

                enemy.Patrol = [];
                enemy.Tactics = null; // fermo davanti a lui, e il contrattacco non lo schiva (SNZ-223)
                var strike = EnemyAttack.StrikeSeconds(content.Abilities.Get(stage.Abilities[0]), content.Parameters.Enemies);
                var blow = Damage.Amount(enemy.Combatant, hero, 1);

                // La parata perfetta: lo scudo si alza un decimo di secondo prima del colpo.
                hero.Health.Restore(hero.Health.Max);
                var (parries, staggers, shown) = (play.PlayerHitFlash.Parries, enemy.StaggersShown, new HashSet<string>());
                void See() => shown.Add(play.Player.Animator.Motion?.Shield ?? "giù");
                host.GetTree().ProcessFrame += See;
                var raisedAt = await Strike(host, enemy, strike - 0.1, () => Input.ActionPress(ShieldAction));
                await Physics(host, 2);
                host.GetTree().ProcessFrame -= See;
                GD.Print($"[test-game] scudo, {name}: alzato {raisedAt:0.00} s dopo il gesto, colpo a {strike:0.00} s, vita {hero.Health.Current}/{hero.Health.Max}, barcolla {enemy.Combatant.IsStaggered}, gesti {string.Join(", ", shown)}");
                Expect(raisedAt >= 0 && hero.Health.Current == hero.Health.Max && enemy.Combatant.IsStaggered && enemy.StaggersShown == staggers + 1
                    && play.PlayerHitFlash.Parries == parries + 1 && shown.Contains("shield_parry"),
                    $"{name}: alzato lo scudo poco prima del colpo, vita {hero.Health.Current}/{hero.Health.Max}, barcolla {enemy.Combatant.IsStaggered} e si vede {enemy.StaggersShown - staggers}, parate {play.PlayerHitFlash.Parries - parries}, gesti {string.Join(", ", shown)}");
                Input.ActionRelease(ShieldAction);

                // Il contrattacco, subito: il danno della classe per il moltiplicatore.
                var counter = Damage.Amount(hero, enemy.Combatant, parry.RiposteScale);
                var health = enemy.Combatant.Health.Current;
                var used = play.PlayerCombat.Attack();
                await Physics(host, 2);
                Expect(used is { IsSuccess: true } && health - enemy.Combatant.Health.Current == Math.Min(health, counter),
                    $"{name}: il contrattacco toglie {health - enemy.Combatant.Health.Current}, atteso {counter} ({used?.Errors.FirstOrDefault()})");
                if (enemy.Combatant.Health.IsDead)
                {
                    continue;
                }

                // Lo scudo alzato da prima: il colpo da davanti perde la riduzione, la resistenza scende, si va più piano.
                await Seconds(host, parry.ParryRearmSeconds + 0.1);
                Input.ActionPress(ShieldAction);
                await Seconds(host, parry.ParrySeconds + 0.1);
                hero.Health.Restore(hero.Health.Max);
                var stamina = guard.Stamina;
                await Hit(host, hero);
                Expect(hero.Health.Max - hero.Health.Current == guard.Reduce(blow) && guard.Stamina < stamina && play.PlayerCombat.PaceShare == (float)parry.PaceShare,
                    $"{name}: con lo scudo alzato il colpo toglie {hero.Health.Max - hero.Health.Current}, atteso {guard.Reduce(blow)} di {blow}; resistenza {stamina} e poi {guard.Stamina}; andatura {play.PlayerCombat.PaceShare}");

                // Di spalle lo scudo non para.
                await Look(host, play, Mathf.Pi);
                await Seconds(host, parry.ParrySeconds + 0.1);
                hero.Health.Restore(hero.Health.Max);
                await Hit(host, hero);
                Expect(hero.Health.Max - hero.Health.Current == blow, $"{name}: di spalle, con lo scudo alzato, il colpo toglie {hero.Health.Max - hero.Health.Current}, atteso {blow}");
                Input.ActionRelease(ShieldAction);

                Damage.Deal(hero, enemy.Combatant, enemy.Combatant.Health.Current, main.Simulation.Events.Publish);
                hero.Health.Restore(hero.Health.Max);
                await Physics(host, 200);
            }
        }
    }

    // Aspetta il prossimo attacco di chi attacca: a <paramref name="at"/> secondi dal gesto fa ciò che si chiede, e torna quando il colpo è partito.
    // Restituisce quando l'ha fatto, dal gesto; −1 se il gesto o il colpo non sono arrivati.
    private static async Task<double> Strike(Node host, Enemy enemy, double at, Action act)
    {
        var (since, done) = (-1.0, -1.0);
        var step = 1.0 / Engine.PhysicsTicksPerSecond;
        for (var frame = 0; frame < MostFrames; frame++)
        {
            await Physics(host, 1);
            if (since < 0 && enemy.IsWindingUp)
            {
                since = 0;
            }
            else if (since >= 0 && !enemy.IsWindingUp)
            {
                return done;
            }
            else if (since >= 0)
            {
                since += step;
            }

            if (since >= at && done < 0)
            {
                act();
                done = since;
            }
        }

        return -1;
    }

    // Aspetta il prossimo colpo che gli toglie vita.
    private static async Task Hit(Node host, Combatant hero)
    {
        for (var frame = 0; frame < MostFrames && hero.Health.Current == hero.Health.Max; frame++)
        {
            await Physics(host, 1);
        }

        await Physics(host, 2);
    }

    private static async Task Look(Node host, TestPlay play, float yaw)
    {
        play.Camera.SetLook(yaw, 0f);
        await Physics(host, 6);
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
