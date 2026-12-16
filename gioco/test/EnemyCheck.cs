using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei nemici (SNZ-21), dalla scena principale coi dati veri e i comandi di prova: ogni stadio di <c>specie.json</c> ha un
/// aspetto con le animazioni <c>idle</c>, <c>walk</c>, <c>attack</c> e <c>death</c>; due nemici girati dall'altra parte non si accorgono
/// di chi sta fermo alle loro spalle, ma lo sentono correre, si girano, lo vedono e lo inseguono, e l'altro lo avvisa; lo raggiungono,
/// preparano il colpo e gli tolgono vita; il personaggio li colpisce con l'attacco base finché il primo muore: fa l'animazione della
/// morte, lascia a terra il suo bottino, dà l'esperienza e dopo un poco sparisce. Chi prepara un colpo alle spalle accende l'avviso fuori
/// schermo (SNZ-94). Nessuna specie scritta qui.
/// </summary>
public static class EnemyCheck
{
    private const int MostFrames = 900;
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("nemici: la prova non ha la cartella di prova");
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
            EveryStageHasItsAnimations(main, failures);
            await Fight(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static void EveryStageHasItsAnimations(Main main, List<string> failures)
    {
        foreach (var species in main.Simulation!.Content.Species.All)
        {
            foreach (var stage in species.Stages)
            {
                var look = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{stage.Visual}.tscn");
                var player = look.GetNodeOrNull<AnimationPlayer>("Model/AnimationPlayer");
                var missing = new[] { "idle", "walk", "attack", "death" }.Where(clip => player?.HasAnimation(clip) != true).ToList();
                if (missing.Count > 0)
                {
                    failures.Add($"nemici: {species.Id}/{stage.Id} ({stage.Visual}) non ha le animazioni {string.Join(", ", missing)}");
                }

                look.Free();
            }
        }
    }

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"nemici: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.Where(definition => CombatCheck.IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).First();
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-21", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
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
        play.Camera.SetLook(0f, 0f); // verso −Z, dove compaiono
        await Physics(host, 2);
        var born = play.Enemies.SpawnEveryStage(Start, 0f, 8f, 3f);
        await Physics(host, 2);
        var enemies = play.Enemies.Enemies.ToList();
        foreach (var enemy in enemies)
        {
            enemy.Patrol = []; // fermi: chi fa la pattuglia girandosi potrebbe vederlo
        }

        var stages = content.Species.All.Sum(species => species.Stages.Count);
        Expect(born == stages && enemies.Count == stages, $"il comando di prova fa nascere {born} nemici, e ne pensano {enemies.Count}, attesi {stages}");
        if (enemies.Count < 2)
        {
            return;
        }

        foreach (var enemy in enemies)
        {
            Expect(enemy.GlobalPosition.DistanceTo(Start) is > 7f and < 12f && enemy.IsDeciding, $"{enemy.Species.Id}/{enemy.Stage.Id} nasce in {enemy.GlobalPosition}, a {enemy.GlobalPosition.DistanceTo(Start):0.0} m");
        }

        // Fermo alle loro spalle non lo sente e non lo vede nessuno.
        await Physics(host, 60);
        Expect(enemies.All(enemy => enemy.Memory.Mode is AiMode.Idle or AiMode.Patrol), $"chi sta fermo alle spalle è notato: {Modes(enemies)}");

        // Correndo si fa sentire: si girano, lo vedono, lo inseguono; anche chi è stato solo avvisato.
        var heard = false;
        for (var frame = 0; frame < 40; frame++)
        {
            play.Player.GlobalPosition += new Vector3(0.16f, 0f, 0f) * (frame % 20 < 10 ? 1f : -1f);
            await Physics(host, 1);
            heard |= enemies.Any(enemy => enemy.Memory.Mode == AiMode.Alert);
        }

        Expect(heard, $"correndo nessuno si mette in allerta: {Modes(enemies)}");
        for (var frame = 0; frame < 240 && !enemies.All(enemy => enemy.Memory.Mode == AiMode.Chase); frame++)
        {
            await Physics(host, 1);
        }

        Expect(enemies.All(enemy => enemy.Memory.Mode == AiMode.Chase && enemy.Memory.Target == hero.Id), $"dopo il rumore non lo inseguono tutti: {Modes(enemies)}");

        // Lo raggiungono, preparano il colpo e lo colpiscono; la camera guarda dall'altra parte, e l'avviso dice chi sta per colpire (SNZ-94).
        play.Camera.SetLook(Mathf.Pi, 0f);
        await Physics(host, 2);
        var early = play.Marks.Shown.Count(mark => mark.Kind == MarkKind.Threat);
        var full = hero.Health.Max;
        var windup = false;
        var warned = false;
        for (var frame = 0; frame < MostFrames && hero.Health.Current == full; frame++)
        {
            await Physics(host, 1);
            windup |= enemies.Any(enemy => enemy.IsWindingUp && enemy.Animation?.CurrentAnimation == "attack");
            warned |= enemies.Any(enemy => enemy.IsWindingUp) && play.Marks.Shown.Any(mark => mark.Kind == MarkKind.Threat);
        }

        Expect(early == 0 && warned, $"preparando il colpo alle spalle non c'è l'avviso «sta per colpire» (prima {early}, durante {warned})");

        Expect(hero.Health.Current < full, $"raggiunto, nessuno gli toglie vita ({hero.Health.Current}/{full}); dove sono: {string.Join(", ", enemies.Select(enemy => $"{enemy.GlobalPosition.DistanceTo(play.Player.GlobalPosition):0.0} m"))}");
        Expect(windup && enemies.Any(enemy => enemy.AttacksShown > 0),
            $"il colpo arriva senza il gesto che lo prepara: {string.Join(", ", enemies.Select(enemy => $"{enemy.Stage.Id} gesti {enemy.AttacksShown}, {enemy.Animation?.CurrentAnimation}, prepara {enemy.IsWindingUp}"))}");
        hero.Protect(1000); // da qui conta solo chi muore per primo

        // Il personaggio colpisce il primo finché muore.
        var target = enemies[0];
        var experience = main.Simulation.State.Progression.ProgressOf(characterId).Experience;
        var items = Items(play);
        for (var blow = 0; blow < 60 && !target.Combatant.Health.IsDead; blow++)
        {
            var way = target.GlobalPosition - play.Player.GlobalPosition;
            if (way.Length() > 1.4f)
            {
                play.Player.PutBack(target.GlobalPosition - (way.Normalized() * 1.2f));
            }

            way = target.GlobalPosition - play.Player.GlobalPosition;
            play.Camera.SetLook(Mathf.Atan2(-way.X, -way.Z), 0f);
            await Physics(host, 3);
            main.Simulation.Tick(new SimTick(0, 5)); // le ricariche
            play.PlayerCombat.Attack();
            await Physics(host, 30);
        }

        Expect(target.Combatant.Health.IsDead && target.HitFlash.Hits > 0, $"colpito, il nemico non muore ({target.Combatant.Health.Current}/{target.Combatant.Health.Max}) o non lampeggia ({target.HitFlash.Hits})");
        await Physics(host, 10);
        Expect(target.IsDying && target.Animation?.CurrentAnimation == "death", $"morto, non fa l'animazione della morte ({target.Animation?.CurrentAnimation})");
        Expect(!play.Enemies.Enemies.Contains(target), "morto, pensa ancora");
        Expect(Items(play) > items, $"morto, non lascia il bottino ({items} pile a terra prima, {Items(play)} dopo)");
        Expect(main.Simulation.State.Progression.ProgressOf(characterId).Experience > experience, "morto, non dà esperienza");
        for (var frame = 0; frame < 400 && GodotObject.IsInstanceValid(target) && target.IsInsideTree(); frame++)
        {
            await Physics(host, 1);
        }

        Expect(!GodotObject.IsInstanceValid(target) || !target.IsInsideTree(), "dopo l'animazione della morte non sparisce");
    }

    private static int Items(TestPlay play) => play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<GroundItem>().Count();

    private static string Modes(IEnumerable<Enemy> enemies) => string.Join(", ", enemies.Select(enemy => $"{enemy.Stage.Id} {enemy.Memory.Mode}"));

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
