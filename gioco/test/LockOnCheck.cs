using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Enemies;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dell'aggancio (SNZ-267), dalla scena principale coi dati veri: un personaggio di una classe che colpisce da vicino davanti a un nemico, con
/// lo sguardo un poco di lato. Tenendo premuto <c>attack</c> la camera si aggancia al nemico (<see cref="ThirdPersonCamera.LockedAt"/>), lo sguardo
/// e il corpo si girano verso di lui e il segno si vede; alzando lo scudo e scattando l'aggancio resta; rilasciando si scioglie e lo sguardo resta
/// dov'è, senza scatti; portato il personaggio oltre <c>combat.lockOnKeepRange</c> col tasto tenuto si scioglie, e non si riaggancia da solo.
/// Nessuna classe né specie scritta qui.
/// </summary>
public static class LockOnCheck
{
    private const string AttackAction = "attack";
    private const string ShieldAction = "shield";

    // Il personaggio dove parte la prova dei nemici (EnemyCheck), il nemico 3 m davanti (verso −Z).
    private static readonly Vector3 Spot = new(-8f, 0f, 3.5f);
    private static readonly Vector3 Post = new(-8f, 0f, 0.5f);

    // Di quanto lo sguardo parte di lato: dentro l'arco dell'aggancio.
    private const float AsideRadians = 0.5f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("aggancio: la prova non ha la cartella di prova");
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
            Press(AttackAction, pressed: false);
            Press(ShieldAction, pressed: false);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        bool Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"aggancio: {failure}");
            }

            return condition;
        }

        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.FirstOrDefault(definition => CombatCheck.IsMelee(content, definition));
        if (!Expect(characterClass is not null, "nei dati nessuna classe colpisce da vicino"))
        {
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-267", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass!.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Spot.X, Spot.Y, Spot.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero || play.Lock is not { } keeper)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte, o l'aggancio");
            return;
        }

        hero.Protect(1000);
        var camera = play.Camera;
        var parameters = content.Parameters.Combat;
        var species = content.Species.All[0].Id;
        play.Player.PutBack(Spot);
        camera.SetLook(AsideRadians, 0f);
        if (!Expect(play.Enemies.SpawnAt(species, Post, 0f) is not null, $"il nemico di {species} non nasce"))
        {
            return;
        }

        await Physics(host, 4);
        var enemy = play.Enemies.Enemies.Single();
        enemy.Combatant.Protect(1000);
        Expect(keeper.Target is null && camera.LockedAt is null, "senza tenere l'attacco la camera è già agganciata");

        // Tenuto: agganciato, lo sguardo e il corpo vanno verso il nemico, il segno si vede.
        Press(AttackAction, pressed: true);
        await Seconds(host, 1.0);
        var toEnemy = Yaw(play.Player.GlobalPosition, enemy.GlobalPosition);
        var lookOff = Mathf.Abs(Mathf.AngleDifference(camera.LookYaw, toEnemy));
        var bodyOff = Mathf.Abs(Mathf.AngleDifference(play.Player.Rotation.Y, toEnemy));
        Expect(keeper.Target == enemy && camera.LockedAt is not null, $"tenendo l'attacco a {Post.DistanceTo(Spot):0.#} m da un nemico davanti la camera non si aggancia (agganciato {keeper.Target?.Name})");
        Expect(lookOff < 0.15f && bodyOff < 0.2f, $"agganciati, lo sguardo ({Mathf.RadToDeg(lookOff):0}°) e il corpo ({Mathf.RadToDeg(bodyOff):0}°) non sono girati verso il nemico");
        Expect(keeper.Painter.Shown, "agganciati, il segno sul nemico non si vede");
        var pitch = Mathf.RadToDeg(camera.LookPitch);
        Expect(pitch >= -(parameters.LockOnMaxDownDegrees + 1) && pitch <= 15f, $"agganciata la camera guarda a {pitch:0}° (da −{parameters.LockOnMaxDownDegrees:0}° a 15°): il nemico non sta all'altezza del busto con l'orizzonte in vista");

        // Lo scudo e lo scatto non lo sciolgono.
        Press(ShieldAction, pressed: true);
        await Seconds(host, 0.3);
        var guarded = keeper.Target == enemy;
        Press(ShieldAction, pressed: false);
        await Physics(host, 2);
        play.Player.AskDash();
        await Physics(host, 2);
        var dashed = play.Player.IsDashing;
        await Seconds(host, 0.3);
        Expect(guarded && dashed && keeper.Target == enemy, $"alzando lo scudo ({guarded}) o scattando ({dashed}) l'aggancio si scioglie");

        // Rilasciato: libero, e lo sguardo resta dov'è.
        var lockedYaw = camera.LookYaw;
        Press(AttackAction, pressed: false);
        await Physics(host, 2);
        var freeYaw = camera.LookYaw;
        await Seconds(host, 0.3);
        Expect(keeper.Target is null && camera.LockedAt is null && !keeper.Painter.Shown, "rilasciando l'attacco la camera resta agganciata, o il segno resta");
        Expect(Mathf.Abs(Mathf.AngleDifference(lockedYaw, freeYaw)) < 0.05f && Mathf.Abs(Mathf.AngleDifference(freeYaw, camera.LookYaw)) < 0.001f,
            $"rilasciando lo sguardo scatta (da {lockedYaw:0.000} a {freeYaw:0.000} e poi {camera.LookYaw:0.000})");

        // Oltre lockOnKeepRange col tasto tenuto si scioglie, e non torna da solo.
        play.Player.PutBack(Spot);
        camera.SetLook(Yaw(Spot, enemy.GlobalPosition), 0f);
        await Physics(host, 2);
        Press(AttackAction, pressed: true);
        await Physics(host, 6);
        var relocked = keeper.Target == enemy;
        var away = enemy.GlobalPosition + new Vector3(0f, 0f, (float)parameters.LockOnKeepRange + 2f);
        play.Player.PutBack(away);
        await Physics(host, 6);
        var loose = keeper.Target is null && camera.LockedAt is null;
        play.Player.PutBack(Spot);
        await Physics(host, 6);
        Expect(relocked && loose && keeper.Target is null, $"oltre {parameters.LockOnKeepRange} m l'aggancio non si scioglie, o torna da solo (agganciato {relocked}, sciolto {loose}, poi {keeper.Target?.Name})");
        Press(AttackAction, pressed: false);

        // Tenuto a lungo e agganciato: i colpi non si fermano (SNZ-267, la persona: «alle volte smette di attaccare»).
        await HoldAndCount(host, play, enemy, failures);
    }

    // Tiene premuto l'attacco agganciato per 10 s, alzando lo scudo a 2 s e scattando a 5 s, e conta i colpi: finita la parata o lo scatto, col tasto ancora tenuto e il
    // nemico agganciato, i colpi riprendono da soli (prima restavano fermi fino a un nuovo clic, e la camera restava agganciata); mai un vuoto più lungo di un colpo
    // con la stamina finita.
    private static async Task HoldAndCount(Node host, TestPlay play, Enemy enemy, List<string> failures)
    {
        play.Player.PutBack(Spot);
        play.Camera.SetLook(Yaw(Spot, enemy.GlobalPosition), 0f);
        await Seconds(host, 1.0);
        var before = play.PlayerCombat.Strikes;
        var last = before;
        var gap = 0;
        var worst = 0;
        var afterShield = 0;
        var afterDash = 0;
        var log = new System.Text.StringBuilder();
        Press(AttackAction, pressed: true);
        var ticks = Engine.PhysicsTicksPerSecond;
        for (var step = 0; step < 10 * ticks; step++)
        {
            if (step == 2 * ticks)
            {
                Press(ShieldAction, pressed: true);
            }
            else if (step == (2 * ticks) + (ticks / 2))
            {
                Press(ShieldAction, pressed: false);
            }
            else if (step == 5 * ticks)
            {
                play.Player.AskDash();
            }

            await Physics(host, 1);
            if (play.PlayerCombat.Strikes == last)
            {
                worst = Math.Max(worst, ++gap);
                continue;
            }

            afterShield += step > (2 * ticks) + (ticks / 2) && step < 5 * ticks ? 1 : 0;
            afterDash += step > 5 * ticks + (ticks / 2) ? 1 : 0;
            last = play.PlayerCombat.Strikes;
            log.Append($" {step / (double)ticks:0.0}");
            gap = 0;
        }

        var stillLocked = play.Lock?.Target == enemy;
        Press(AttackAction, pressed: false);
        var worstSeconds = worst / (double)ticks;
        GD.Print($"aggancio: colpi in 10 s {last - before}; vuoto massimo {worstSeconds:0.00} s; istanti{log}; agganciato {stillLocked}");
        if (!stillLocked || afterShield < 2 || afterDash < 2 || worstSeconds > 2.2)
        {
            failures.Add($"aggancio: tenendo premuto l'attacco agganciato per 10 s (scudo a 2 s, scatto a 5 s) i colpi dopo lo scudo sono {afterShield} e dopo lo scatto {afterDash} (almeno 2 ciascuno), "
                + $"il vuoto massimo {worstSeconds:0.0} s (al più 2,2), agganciato alla fine {stillLocked}");
        }
    }

    // L'angolo che guarda da `from` verso `to`: con 0 si guarda verso −Z.
    private static float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(-(to.X - from.X), -(to.Z - from.Z));

    // Il tasto come lo preme chi gioca: l'evento arriva al gioco, e lo stato dell'azione resta finché non lo si rilascia.
    private static void Press(string action, bool pressed)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = pressed ? 1f : 0f });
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
