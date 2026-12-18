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
/// Livello 2 del guerriero che si volta verso il nemico quando colpisce (SNZ-356, al posto dell'aggancio di SNZ-267), dalla scena principale coi dati
/// veri: un personaggio di una classe che colpisce da vicino, il nemico più basso dei dati di lato, fuori dall'arco del colpo ma dentro quello in cui ci si
/// volta. Con un clic il corpo si volta verso il nemico, in fretta ma senza scatti, e il colpo lo prende; la camera resta dov'era, alla sua altezza.
/// Tenendo premuto la camera non si aggancia e il corpo resta verso il nemico; senza nemici vicini si colpisce dove si guarda e il corpo non si volta.
/// Tenendo premuto a lungo vicino al nemico, i colpi riprendono da soli dopo lo scudo e lo scatto (SNZ-267). Nessuna classe né specie scritta qui.
/// </summary>
public static class StrikeTurnCheck
{
    private const string AttackAction = "attack";
    private const string ShieldAction = "shield";

    // Il personaggio dove parte la prova dei nemici (EnemyCheck), con lo sguardo verso −Z.
    private static readonly Vector3 Spot = new(-8f, 0f, 3.5f);

    // Il nemico basso di lato: a 1,4 m, a 54° dallo sguardo. Fuori dall'arco del colpo base (100°, ±50°), dentro quello in cui ci si volta.
    private const float AsideRadians = 0.95f;
    private const float AsideMeters = 1.4f;

    // Il corpo che si volta in un passo di fisica di più di così scatta.
    private const float MostStepDegrees = 25f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("colpo voltato: la prova non ha la cartella di prova");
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
                failures.Add($"colpo voltato: {failure}");
            }

            return condition;
        }

        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.FirstOrDefault(definition => CombatCheck.IsMelee(content, definition));
        var lowest = content.Species.All.Where(species => species.Stages.Count > 0 && species.Stages[0].Body is not null)
            .OrderBy(species => species.Stages[0].Body!.EyeHeight).FirstOrDefault();
        if (!Expect(characterClass is not null && lowest is not null, "nei dati nessuna classe colpisce da vicino, o nessun nemico ha un corpo"))
        {
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-356", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass!.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Spot.X, Spot.Y, Spot.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        hero.Protect(1000);
        var camera = play.Camera;
        play.Player.PutBack(Spot);
        camera.SetLook(0f, 0f);
        var post = Spot + new Vector3(-Mathf.Sin(AsideRadians) * AsideMeters, 0f, -Mathf.Cos(AsideRadians) * AsideMeters);
        if (!Expect(play.Enemies.SpawnAt(lowest!.Id, post, 0f) is not null, $"il nemico di {lowest.Id} non nasce"))
        {
            return;
        }

        await Seconds(host, 0.5);
        var enemy = play.Enemies.Enemies.Single();
        var (lookYaw, lookPitch) = (camera.LookYaw, camera.LookPitch);
        var health = enemy.Combatant.Health.Current;
        Expect(Mathf.Abs(Mathf.AngleDifference(play.Player.Rotation.Y, lookYaw)) < 0.05f, "prima del colpo il corpo non guarda dove guarda la camera");

        // Un clic: il corpo si volta verso il nemico basso di lato, senza scatti, e il colpo lo prende; la camera resta ferma.
        var worstStep = 0f;
        var last = play.Player.Rotation.Y;
        Press(AttackAction, pressed: true);
        await Physics(host, 1);
        Press(AttackAction, pressed: false);
        worstStep = Mathf.Max(worstStep, Mathf.Abs(Mathf.AngleDifference(last, play.Player.Rotation.Y)));
        last = play.Player.Rotation.Y;
        for (var step = 0; step < Engine.PhysicsTicksPerSecond / 3; step++)
        {
            await Physics(host, 1);
            worstStep = Mathf.Max(worstStep, Mathf.Abs(Mathf.AngleDifference(last, play.Player.Rotation.Y)));
            last = play.Player.Rotation.Y;
        }

        var bodyOff = Mathf.Abs(Mathf.AngleDifference(play.Player.Rotation.Y, Yaw(play.Player.GlobalPosition, enemy.GlobalPosition)));
        Expect(bodyOff < 0.2f, $"dopo un clic col nemico basso ({lowest.Id}) di lato il corpo non è voltato verso di lui (ne manca {Mathf.RadToDeg(bodyOff):0}°)");
        Expect(Mathf.RadToDeg(worstStep) <= MostStepDegrees, $"il corpo si volta a scatti: {Mathf.RadToDeg(worstStep):0}° in un passo (al più {MostStepDegrees:0})");
        Expect(enemy.Combatant.Health.Current < health, $"il colpo non prende il nemico basso ({lowest.Id}) di lato: vita {enemy.Combatant.Health.Current} di {health}");
        Expect(Same(camera, lookYaw, lookPitch), $"colpendo la camera si muove (da {lookYaw:0.000}/{lookPitch:0.000} a {camera.LookYaw:0.000}/{camera.LookPitch:0.000})");
        enemy.Combatant.Protect(1000);

        // Tenuto: la camera non si aggancia, e a ogni colpo col nemico ancora ben davanti (che intanto si muove) il corpo gli si volta.
        var ticks = Engine.PhysicsTicksPerSecond;
        var (struck, checks, missed, due, worstOff) = (play.PlayerCombat.Strikes, 0, 0, -1, 0f);
        Press(AttackAction, pressed: true);
        for (var step = 0; step < 2 * ticks; step++)
        {
            await Physics(host, 1);
            var toEnemy = Yaw(play.Player.GlobalPosition, enemy.GlobalPosition);
            if (play.PlayerCombat.Strikes != struck)
            {
                struck = play.PlayerCombat.Strikes;
                var ahead = Mathf.Abs(Mathf.AngleDifference(camera.LookYaw, toEnemy)) < Mathf.DegToRad(60f) && play.Player.GlobalPosition.DistanceTo(enemy.GlobalPosition) < 2.5f;
                due = ahead ? step + (ticks * 3 / 10) : -1;
            }
            else if (step == due)
            {
                var off = Mathf.Abs(Mathf.AngleDifference(play.Player.Rotation.Y, toEnemy));
                (checks, missed, worstOff) = (checks + 1, missed + (off < 0.3f ? 0 : 1), Mathf.Max(worstOff, off));
            }
        }

        Expect(Same(camera, lookYaw, lookPitch), $"tenendo premuto l'attacco la camera si muove (da {lookYaw:0.000}/{lookPitch:0.000} a {camera.LookYaw:0.000}/{camera.LookPitch:0.000})");
        Expect(checks > 0 && missed == 0, $"tenendo premuto l'attacco il corpo non si volta verso il nemico a ogni colpo: {missed} colpi su {checks} con il nemico davanti (scarto massimo {Mathf.RadToDeg(worstOff):0}°)");
        Press(AttackAction, pressed: false);
        await Seconds(host, 1.0);

        // Lontano dai nemici: si colpisce dove si guarda, e il corpo non si volta.
        var away = Spot + new Vector3(0f, 0f, 12f);
        play.Player.PutBack(away);
        camera.SetLook(0f, 0f);
        await Seconds(host, 0.5);
        var before = play.PlayerCombat.Strikes;
        Press(AttackAction, pressed: true);
        await Physics(host, 1);
        Press(AttackAction, pressed: false);
        await Seconds(host, 0.4);
        Expect(play.PlayerCombat.Strikes > before && Mathf.Abs(Mathf.AngleDifference(play.Player.Rotation.Y, camera.LookYaw)) < 0.05f,
            $"senza nemici vicini il colpo ({play.PlayerCombat.Strikes - before}) non va dove si guarda: il corpo è a {Mathf.RadToDeg(Mathf.AngleDifference(play.Player.Rotation.Y, camera.LookYaw)):0}° dallo sguardo");
        await Seconds(host, 1.0);

        // Tenuto a lungo vicino al nemico: i colpi non si fermano (SNZ-267, la persona: «alle volte smette di attaccare»).
        await HoldAndCount(host, play, enemy, failures);
    }

    // Tiene premuto l'attacco vicino al nemico per 10 s, alzando lo scudo a 2 s e scattando a 5 s (e poi tornando sul nemico), e conta i colpi: finita la parata o
    // lo scatto, col tasto ancora tenuto e il nemico davanti, i colpi riprendono da soli; mai un vuoto più lungo di un colpo con la stamina finita.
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
            else if (step == 5 * ticks + (ticks / 2))
            {
                // Finito lo scatto si torna sul nemico e lo si guarda, come chi gioca: i colpi riprendono quando è di nuovo davanti.
                var back = (play.Player.GlobalPosition - enemy.GlobalPosition) with { Y = 0f };
                var near = enemy.GlobalPosition + ((back.LengthSquared() > 0.01f ? back.Normalized() : Vector3.Back) * 1.2f);
                play.Player.PutBack(new Vector3(near.X, play.Player.GlobalPosition.Y, near.Z));
                play.Camera.SetLook(Yaw(play.Player.GlobalPosition, enemy.GlobalPosition), 0f);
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

        Press(AttackAction, pressed: false);
        var worstSeconds = worst / (double)ticks;
        GD.Print($"colpo voltato: colpi in 10 s {last - before}; vuoto massimo {worstSeconds:0.00} s; istanti{log}; alla fine a {play.Player.GlobalPosition.DistanceTo(enemy.GlobalPosition):0.0} m dal nemico");
        if (afterShield < 2 || afterDash < 2 || worstSeconds > 2.2)
        {
            failures.Add($"colpo voltato: tenendo premuto l'attacco vicino al nemico per 10 s (scudo a 2 s, scatto a 5 s) i colpi dopo lo scudo sono {afterShield} e dopo lo scatto {afterDash} "
                + $"(almeno 2 ciascuno), il vuoto massimo {worstSeconds:0.0} s (al più 2,2)");
        }
    }

    // La camera guarda ancora con questa imbardata e questa inclinazione.
    private static bool Same(ThirdPersonCamera camera, float yaw, float pitch) =>
        Mathf.Abs(Mathf.AngleDifference(camera.LookYaw, yaw)) < 0.01f && Mathf.Abs(camera.LookPitch - pitch) < 0.01f;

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
