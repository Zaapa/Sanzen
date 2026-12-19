using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del boss (SNZ-40), dalla scena principale coi dati veri, da soli: il comando «boss» della console porta alla soglia della sala del
/// boss dell'ultimo piano, col Re dei Lumi dentro. Le durate dei dati sono quelle delle clip, e il modello e la luce hanno le animazioni delle
/// mosse. Poi le mosse, scelte dal caso fissato: la Giravolta colpisce all'istante della clip, avanza dei suoi metri e non passa un muro; andata
/// a vuoto lo fa inciampare, e scoperto prende più danno; il Salto fa partire l'anello che brucia chi sta a terra e non chi salta; l'Editto chiama
/// i suoi; il buio spegne le luci attorno, lo fa riapparire lontano da chi gioca e dura poco, poi la luce torna con la mossa dopo. Ucciso, si apre
/// l'uscita verso la città, e chi la usa ci arriva con ciò che ha addosso.
/// </summary>
public static class BossCheck
{
    private const string Tag = "[test-boss]";
    private const int MostFrames = 60 * 12;
    private const string ShieldAction = "shield";

    /// <summary>Dove salvare le piante delle mosse, per la persona; <c>null</c> per non salvarle.</summary>
    public static string? Captures
    {
        get => Picture.Folder;
        set => Picture.Folder = value;
    }

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("boss: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await Frames(host, 1);
        try
        {
            Localization.SetLanguage("it", persist: false);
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

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"boss: {failure}");
            }
            else
            {
                GD.Print($"{Tag} ok: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-40", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 4);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero || play.Play?.Carried is not { } carried)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        // Il comando «boss»: l'ultimo piano, alla soglia della sala, e il boss nella sala.
        var trial = play.GetNode<LevelTrial>("LevelTrial");
        var outcome = play.Commands.Submit("boss");
        var floors = trial.Floors!.Floors!;
        var last = floors.PlaceOf(floors.Count);
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == last && play.Enemies.Enemies.Any(enemy => enemy.Boss is not null), 900);
        Expect(outcome is { Done: true, Key: DebugCommands.BossKey } && arrived, $"«boss» non porta nella sala del boss: esito {outcome?.Key}, luogo {trial.Level?.Plan.Level.Name}, nemici {play.Enemies.Enemies.Count}");
        if (!arrived)
        {
            return;
        }

        var boss = play.Enemies.Enemies.First(enemy => enemy.Boss is not null);
        var fighter = boss.Boss!;
        var threshold = trial.Level!.Plan.Markers.Single(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Threshold);
        var door = trial.Shown!.Position + new Vector3(threshold.X, threshold.Layer - 1, threshold.Z);
        var distance = play.Player.GlobalPosition.DistanceTo(boss.GlobalPosition);
        Expect(play.Player.GlobalPosition.DistanceTo(door) < 6f && distance is > 5f and < 45f,
            $"il personaggio arriva alla soglia della sala ({play.Player.GlobalPosition.DistanceTo(door):0.0} m), davanti al boss ({distance:0.0} m)");
        Expect(boss.Stage.Rank == StageRank.Boss && boss.Combatant.Health.Max > content.Species.All.Where(species => species.Stages.All(stage => stage.Boss is null)).SelectMany(species => species.Stages).Max(stage => stage.BaseStats.MaxHealth),
            $"il boss ha più vita degli altri ({boss.Combatant.Health.Max})");

        Clips(boss, fighter.Boss, Expect);

        // La sala del trono (SNZ-353): il Re al suo punto, la grata aperta finché lo scontro non comincia.
        var point = play.Enemies.Points.FirstOrDefault(one => one.Name == BossPoints.Boss);
        Expect(point.Name is not null && Flat(boss.Home - point.At) < 0.6f, $"il boss compare al punto «boss» della sala ({point.At}), è in {boss.Home}");
        var grates = trial.Level!.GetChildren().OfType<BossGrate>().ToList();
        Expect(grates.Count == 1 && !grates[0].IsClosed, $"la sala ha una grata all'ingresso, aperta prima dello scontro ({grates.Count}, chiusa {grates.FirstOrDefault()?.IsClosed})");
        var grate = grates.FirstOrDefault();
        if (grate is null)
        {
            return;
        }

        // SNZ-399: la grata sono i due modelli veri. Aperta si vede la copia aperta del livello, la chiusa no, e il vano non ferma nessuno.
        Expect(grate is { OpenCopy: not null, ClosedModel: not null, IsOpenCopyShown: true } && !grate.ClosedModel.IsVisibleInTree() && !Stops(grate, play),
            $"aperta, la grata è la copia aperta del livello ({grate.OpenCopy?.Piece.Id.Value}, si vede {grate.IsOpenCopyShown}), la chiusa ({grate.ClosedModel?.Name}) non si vede e il vano non ferma (ferma {Stops(grate, play)})");

        // Da qui il boss lo vede e lo insegue: un colpo piccolo lo sveglia.
        boss.Patrol = [];
        var home = boss.GlobalPosition;
        var toward = ((play.Player.GlobalPosition - home) with { Y = 0f }).Normalized();
        Damage.Deal(hero, boss.Combatant, 1, main.Simulation.Events.Publish);
        await Physics(host, 2);

        Picture.Start(home, toward);
        var open = await Sweep(host, main, play, boss, hero, home, toward, Expect);
        Expect(grates.Count == 1 && grates[0].IsClosed, "alla prima mossa del boss la grata dell'ingresso si chiude");
        await Seconds(host, 0.5);
        Expect(grate is { IsOpenCopyShown: false, ClosedModel: { } down } && down.IsVisibleInTree() && Mathf.Abs(down.GlobalPosition.Y - grate.GlobalPosition.Y) < 0.01f && Stops(grate, play),
            $"chiusa, al posto della copia aperta (si vede {grate.IsOpenCopyShown}) c'è il modello chiuso, sceso fino a terra (a {grate.ClosedModel?.GlobalPosition.Y - grate.GlobalPosition.Y:0.00} m), e il vano ferma il passaggio (ferma {Stops(grate, play)})");
        await Wipe(host, boss, hero, grate, play, home, toward, Expect);
        Picture.Save("01-giravolta-a-segno");
        await Shield(host, main, play, boss, hero, home, toward, open, Expect);
        Picture.Start(home, toward);
        await Stumble(host, main, play, boss, hero, home, toward, Expect);
        Picture.Save("02-giravolta-a-vuoto-inciampo");
        Picture.Start(home, toward);
        await Wall(host, main, play, boss, hero, home, toward, Expect);
        Picture.Save("03-giravolta-contro-il-muro");
        Picture.Start(home, toward);
        await Vault(host, main, play, boss, hero, home, toward, jumping: false, Expect);
        Picture.Save("04-salto-anello-a-terra");
        Picture.Start(home, toward);
        await Vault(host, main, play, boss, hero, home, toward, jumping: true, Expect);
        Picture.Save("05-salto-anello-saltando");
        Picture.Start(home, toward);
        await Edict(host, main, play, boss, hero, home, toward, Expect);
        Picture.Save("06-editto");
        Picture.Start(home, toward);
        await Darkness(host, main, play, boss, hero, home, toward, Expect);
        Picture.Save("07-buio");
        await Death(host, main, play, trial, boss, hero, carried, Expect);
    }

    // SNZ-399: tutto il gruppo KO, lo scontro è perso. Chi decide rimette il byte calmo nei gesti del boss, e la grata si riapre: torna la copia
    // aperta e il vano non ferma più. Poi il personaggio si rialza, per le prove dopo.
    private static async Task Wipe(Node host, Enemy boss, Combatant hero, BossGrate grate, TestPlay play, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        hero.Health.Lose(hero.Health.Current);
        hero.Health.Down();
        var calmed = await Until(host, () => !grate.IsClosed && !fighter.IsEngaged, MostFrames);
        var gestures = boss.Gestures;
        await Seconds(host, 0.5);
        expect(calmed && gestures == BossShow.Calm && grate.IsOpenCopyShown == true && grate.ClosedModel?.IsVisibleInTree() == false && !Stops(grate, play),
            $"col gruppo tutto KO la grata si riapre (aperta {!grate.IsClosed}, scontro {fighter.IsEngaged}, gesti {gestures}, copia aperta {grate.IsOpenCopyShown}, ferma {Stops(grate, play)})");
        // Rialzato, la prossima mossa del boss (la Giravolta, da vicino, come nella prima prova) ricomincia lo scontro e richiude; finita quella, la
        // vita torna piena per le prove dopo.
        hero.Health.Rescue(hero.Health.Max);
        await Ready(host, play, boss, hero, home, toward, 2.5f, 0);
        var again = await Until(host, () => grate.IsClosed && fighter.IsEngaged, MostFrames);
        for (var frame = 0; frame < MostFrames && fighter.IsBusy; frame++)
        {
            Hold(play, boss, toward, 2.5f);
            await Physics(host, 1);
        }

        await Seconds(host, 0.5);
        expect(again && grate.IsOpenCopyShown == false && Stops(grate, play), $"rialzato il gruppo, la prossima mossa del boss richiude la grata (chiusa {grate.IsClosed}, ferma {Stops(grate, play)})");
        hero.Health.Restore(hero.Health.Max);
    }

    // Se il vano della grata ferma chi passa: un raggio sullo strato dei corpi attraverso il vano, a un metro da terra, tocca il corpo della grata.
    private static bool Stops(BossGrate grate, TestPlay play)
    {
        var (from, to) = (grate.GlobalTransform * new Vector3(0f, 1f, -0.8f), grate.GlobalTransform * new Vector3(0f, 1f, 1.2f));
        var query = PhysicsRayQueryParameters3D.Create(from, to, 1u, [play.Player.GetRid()]);
        var hit = grate.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 && hit["collider"].AsGodotObject() == grate.GetNode("Body");
    }

    // Le durate dei dati sono quelle delle clip del modello, e la luce ha le sue.
    private static void Clips(Enemy boss, BossDef data, Action<bool, string> expect)
    {
        var model = boss.Animation!;
        var lantern = boss.Glow;
        void Clip(string clip, double seconds, string light)
        {
            var has = model.HasAnimation(clip);
            expect(has && Math.Abs(model.GetAnimation(clip).Length - seconds) < 0.02, $"la clip {clip} dura {(has ? model.GetAnimation(clip).Length : -1):0.000} s, i dati {seconds:0.000} s");
            expect(lantern?.HasAnimation(light) == true, $"la luce (Lantern) ha {light}");
        }

        foreach (var move in data.Moves)
        {
            Clip(move.Clip, move.Seconds, move.Lantern);
            if (move.Relight is { } relight)
            {
                expect(lantern?.HasAnimation(relight) == true, $"la luce ha la riaccensione {relight}");
            }

            if (move.Stumble is { } stumble)
            {
                Clip(stumble.Clip, stumble.Seconds, stumble.Lantern);
            }

            if (move.Dark is { } dark)
            {
                Clip(dark.Clip, dark.Seconds, dark.Lantern);
            }
        }
    }

    // La Giravolta che lo prende: il colpo arriva all'istante della clip, non prima, e la luce è quella della mossa.
    // Restituisce quanto toglie il primo colpo.
    private static async Task<int> Sweep(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var sweep = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Sweep);
        var first = main.Simulation!.Content.Abilities.Get(sweep.Ability!.Value) is { } ability ? ability.WindupSeconds!.Value + ability.Pulses![0] : 0;
        await Ready(host, play, boss, hero, home, toward, 2.5f, 0);
        var health = hero.Health.Current;
        (double Clock, double Clip)? at = null;
        var colour = string.Empty;
        var lost = 0;
        for (var frame = 1; frame <= MostFrames && fighter.IsBusy; frame++)
        {
            Hold(play, boss, toward, 2.5f);
            await Physics(host, 1);
            Picture.Step(boss, play);
            colour = colour.Length == 0 && boss.Glow?.CurrentAnimation.ToString() is { Length: > 0 } now ? now : colour;
            if (at is null && hero.Health.Current < health)
            {
                at = (frame / (double)Engine.PhysicsTicksPerSecond, boss.Animation!.CurrentAnimationPosition);
                lost = health - hero.Health.Current;
            }
        }

        // Chi decide conta i passi di fisica: il colpo è all'istante dei dati. La clip, che va col tempo vero, è nella finestra del colpo (da windup).
        var tick = 1.0 / Engine.PhysicsTicksPerSecond;
        var windup = first - main.Simulation.Content.Abilities.Get(sweep.Ability!.Value)!.Pulses![0];
        expect(at is { } hit && Math.Abs(hit.Clock - first) <= 2 * tick && hit.Clip >= windup - tick,
            $"la Giravolta colpisce a {at?.Clock:0.000} s dall'inizio della mossa (dati {first:0.000} s), a {at?.Clip:0.000} s della clip (il colpo comincia a {windup:0.000} s)");
        expect(colour == sweep.Lantern, $"durante la Giravolta la luce fa {colour}, non {sweep.Lantern}");
        return lost;
    }

    // Lo scudo contro la Giravolta (SNZ-190, al posto di ShieldCheck, che il boss lo salta): alzato poco prima del primo colpo è una parata
    // perfetta, il colpo non toglie niente e il boss barcolla; tenuto alzato da prima, il colpo da davanti toglie meno di quanto toglie senza.
    private static async Task Shield(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, int open, Action<bool, string> expect)
    {
        if (hero.Guard is not { } guard)
        {
            expect(false, "il personaggio della prova non ha lo scudo (guard)");
            return;
        }

        var fighter = boss.Boss!;
        var sweep = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Sweep);
        var ability = main.Simulation!.Content.Abilities.Get(sweep.Ability!.Value);
        var first = ability.WindupSeconds!.Value + ability.Pulses![0];
        var yaw = Mathf.Atan2(toward.X, toward.Z); // guarda il boss
        var tick = 1.0 / Engine.PhysicsTicksPerSecond;
        try
        {
            // La parata perfetta: lo scudo si alza un decimo di secondo prima del primo colpo.
            Input.ActionRelease(ShieldAction);
            await Seconds(host, guard.Definition.ParryRearmSeconds + 0.1);
            await Ready(host, play, boss, hero, home, toward, 2.5f, 0);
            var parries = play.PlayerHitFlash.Parries;
            var (staggered, hurt, raised) = (false, false, false);
            for (var frame = 1; frame <= MostFrames && (fighter.IsBusy || boss.Combatant.IsStaggered); frame++)
            {
                Hold(play, boss, toward, 2.5f);
                play.Camera.SetLook(yaw, 0f);
                if (!raised && frame * tick >= first - 0.1)
                {
                    Input.ActionPress(ShieldAction);
                    raised = true;
                }

                await Physics(host, 1);
                staggered |= boss.Combatant.IsStaggered;
                hurt |= frame * tick <= first + (2 * tick) && hero.Health.Current < hero.Health.Max;
            }

            expect(raised && !hurt && staggered && play.PlayerHitFlash.Parries > parries,
                $"lo scudo alzato poco prima della Giravolta para: ferito {hurt}, barcolla {staggered}, parate {play.PlayerHitFlash.Parries - parries}");

            // Lo scudo alzato da prima: il primo colpo toglie meno.
            Input.ActionRelease(ShieldAction);
            await Seconds(host, guard.Definition.ParryRearmSeconds + 0.1);
            Input.ActionPress(ShieldAction);
            await Seconds(host, guard.Definition.ParrySeconds + 0.1);
            await Ready(host, play, boss, hero, home, toward, 2.5f, 0);
            var lost = 0;
            for (var frame = 1; frame <= MostFrames && fighter.IsBusy; frame++)
            {
                Hold(play, boss, toward, 2.5f);
                play.Camera.SetLook(yaw, 0f);
                await Physics(host, 1);
                if (lost == 0 && hero.Health.Current < hero.Health.Max)
                {
                    lost = hero.Health.Max - hero.Health.Current;
                }
            }

            expect(lost > 0 && lost < open, $"con lo scudo alzato da prima il colpo della Giravolta toglie {lost}, senza {open}");
        }
        finally
        {
            Input.ActionRelease(ShieldAction);
        }
    }

    // La Giravolta a vuoto: chi si allontana non è preso; avanza dei suoi metri, inciampa, e scoperto prende più danno.
    private static async Task Stumble(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var sweep = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Sweep);
        var stumbles = fighter.Made.Stumbles;
        await Ready(host, play, boss, hero, home, toward, 4.5f, 0);
        var from = boss.GlobalPosition;
        var health = hero.Health.Current;
        var exposed = false;
        var stumbling = false;
        var normal = Damage.Amount(hero, boss.Combatant, 1);
        var more = normal;
        for (var frame = 0; frame < MostFrames && (fighter.IsBusy || frame < 2); frame++)
        {
            Hold(play, boss, toward, 7f); // si allontana: la Giravolta va a vuoto
            await Physics(host, 1);
            Picture.Step(boss, play);
            if (boss.Combatant.ExposedSecondsLeft > 0 && !exposed)
            {
                exposed = true;
                more = Damage.Amount(hero, boss.Combatant, 1);
            }

            stumbling |= boss.Animation!.CurrentAnimation == sweep.Stumble!.Clip;
        }

        var advanced = Flat(boss.GlobalPosition - from);
        var metres = sweep.Advance!.MetresAt(sweep.Advance.EndSeconds);
        expect(hero.Health.Current == health, $"allontanandosi la Giravolta non lo prende ({health} -> {hero.Health.Current})");
        expect(Math.Abs(advanced - metres) < 0.5, $"la Giravolta avanza di {advanced:0.00} m, i dati {metres:0.00} m");
        expect(fighter.Made.Stumbles == stumbles + 1 && stumbling && exposed && more > normal,
            $"andata a vuoto inciampa (inciampi {fighter.Made.Stumbles - stumbles}, clip {stumbling}, scoperto {exposed}, danno {normal} -> {more})");
    }

    // La Giravolta contro un muro: non lo passa.
    private static async Task Wall(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var wall = new StaticBody3D { Name = "BossCheckWall", CollisionLayer = 3, CollisionMask = 0 };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8f, 1.6f, 0.4f) } }); // basso: lui vede oltre, il suo corpo no
        boss.GetParent().AddChild(wall);
        var gap = 1.6f;
        wall.GlobalPosition = home + (toward * gap) + (Vector3.Up * 0.8f);
        wall.LookAt(wall.GlobalPosition + toward, Vector3.Up);
        Picture.Wall(home + (toward * gap), toward, 4f);
        await Ready(host, play, boss, hero, home, toward, 4.5f, 0);
        var most = 0f;
        for (var frame = 0; frame < MostFrames && (fighter.IsBusy || frame < 2); frame++)
        {
            Hold(play, boss, toward, 4.5f, home);
            await Physics(host, 1);
            Picture.Step(boss, play);
            most = Mathf.Max(most, (boss.GlobalPosition - home).Dot(toward));
        }

        expect(most < gap, $"la Giravolta non passa il muro a {gap:0.0} m: arriva a {most:0.00} m");
        wall.QueueFree();
        await Physics(host, 2);
    }

    // Il Salto: l'anello brucia chi sta a terra, non chi salta.
    private static async Task Vault(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, bool jumping, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var vault = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Vault);
        var burnt = fighter.Done.Burnt;
        await Ready(host, play, boss, hero, home, toward, 5f, 0.5);
        var started = fighter.Move >= 0 && fighter.Boss.Moves[fighter.Move].Kind == BossMoveKind.Vault;
        var health = hero.Health.Current;
        var ring = false;
        for (var frame = 0; frame < MostFrames && (fighter.IsBusy || frame < 90); frame++)
        {
            Hold(play, boss, toward, 5f, home, jumping ? 1.2f : 0f);
            await Physics(host, 1);
            Picture.Step(boss, play);
            ring |= boss.GetParent().GetNodeOrNull("FireRing") is not null;
        }

        if (jumping)
        {
            expect(started && ring && hero.Health.Current == health && fighter.Done.Burnt == burnt, $"saltando l'anello non brucia ({health} -> {hero.Health.Current}, anello {ring})");
        }
        else
        {
            expect(started && ring && hero.Health.Current < health && fighter.Done.Burnt == burnt + 1,
                $"a terra l'anello del Salto ({vault.Lantern}) brucia una volta ({health} -> {hero.Health.Current}, bruciature {fighter.Done.Burnt - burnt}, anello {ring})");
        }
    }

    // L'Editto: i suoi arrivano.
    private static async Task Edict(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var summon = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Edict).Summon!;
        var before = play.Enemies.Enemies.Count;
        var already = play.Enemies.Enemies.ToHashSet();
        await Ready(host, play, boss, hero, home, toward, 2f, 0.7);
        for (var frame = 0; frame < MostFrames && fighter.IsBusy; frame++)
        {
            Hold(play, boss, toward, 2f, home);
            await Physics(host, 1);
            Picture.Step(boss, play);
        }

        var called = play.Enemies.Enemies.Where(enemy => enemy != boss).ToList();
        var reinforcements = play.Enemies.Points.Where(one => one.Name == BossPoints.Summon).Select(one => one.At).ToList();
        expect(reinforcements.Count > 0 && called.Where(enemy => !already.Contains(enemy)).All(enemy => reinforcements.Any(at => Flat(enemy.Home - at) < 0.5f)),
            $"i goblin dell'Editto entrano dai punti «rinforzo» ({reinforcements.Count} punti)");
        expect(called.Count == before - 1 + summon.Count && called.All(enemy => enemy.Species.Id == summon.SpeciesId),
            $"l'Editto chiama {summon.Count} {summon.SpeciesId}: ne arrivano {called.Count - (before - 1)}");
        foreach (var enemy in called)
        {
            Damage.Deal(hero, enemy.Combatant, enemy.Combatant.Health.Current, main.Simulation!.Events.Publish);
        }

        await Physics(host, 10);
    }

    // Il buio: le luci attorno si spengono e restano gli occhi; riappare lontano da chi gioca; dura poco, e la luce torna con la mossa dopo.
    private static async Task Darkness(Node host, Main main, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, Action<bool, string> expect)
    {
        var fighter = boss.Boss!;
        var dark = fighter.Boss.Moves.First(move => move.Kind == BossMoveKind.Darkness);
        await Ready(host, play, boss, hero, home, toward, 2f, 0.95);
        var started = fighter.Move >= 0 && fighter.Boss.Moves[fighter.Move].Kind == BossMoveKind.Darkness;
        var (darkFrames, darkened, far, next) = (0, 0, float.MaxValue, (BossShow?)null);
        var heroAt = play.Player.GlobalPosition;
        var outside = 0;
        var (blackFrames, flashFrames, uncovered) = (0, 0, 0); // SNZ-394: il velo nero, il lampo, e il buio senza velo
        for (var frame = 0; frame < MostFrames && (fighter.IsBusy || frame < 2) && next is null; frame++)
        {
            play.Player.PutBack(heroAt);
            await Physics(host, 1);
            Picture.Step(boss, play);
            if (fighter.IsDark)
            {
                outside = Math.Max(outside, boss.GetTree().Root.FindChildren("*", nameof(Light3D), true, false).OfType<Light3D>()
                    .Count(light => light is not DirectionalLight3D && !light.Visible && !light.IsInGroup(LevelPlace.LightGroup(BossPoints.DarkGroup))));
                darkFrames++;
                darkened = Math.Max(darkened, fighter.Darkened);
                var covered = fighter.Veil is { IsCovering: true };
                blackFrames += fighter.Shade == BossShade.Black ? 1 : 0;
                flashFrames += fighter.Shade == BossShade.Flash ? 1 : 0;
                uncovered += (fighter.Shade == BossShade.Black) != covered ? 1 : 0;
                far = Mathf.Min(far, Flat(boss.GlobalPosition - play.Player.GlobalPosition));
            }
            else if (darkFrames > 0 && fighter.Shown.Kind == BossShowKind.Move)
            {
                next = fighter.Shown;
            }
        }

        var seconds = darkFrames / (double)Engine.PhysicsTicksPerSecond;
        expect(started && darkened > 0 && outside == 0, $"col buio si spengono le luci del gruppo «buio» della sala ({darkened}), e nessun'altra ({outside})");
        expect(far >= dark.Dark!.AwayMetres - 0.1f, $"al buio riappare lontano da chi gioca: a {far:0.0} m, almeno {dark.Dark.AwayMetres:0.0}");
        var ticks = (double)Engine.PhysicsTicksPerSecond;
        var flash = dark.Dark.FlashSeconds;
        expect(seconds >= BossDef.LeastDarkSeconds - 0.1 && seconds <= BossDef.MostDarkSeconds, $"il buio dura {seconds:0.00} s, da {BossDef.LeastDarkSeconds} a {BossDef.MostDarkSeconds} s");
        expect(blackFrames / ticks >= BossDef.LeastDarkSeconds - flash - 0.1 && uncovered == 0,
            $"al buio il velo nero copre tutto per {blackFrames / ticks:0.00} s (fotogrammi neri senza velo o velo senza nero: {uncovered})");
        expect(Math.Abs((flashFrames / ticks) - flash) <= 0.05, $"il lampo prima dell'attacco dura {flashFrames / ticks:0.00} s, nei dati {flash:0.00}");
        expect(fighter.Veil is { IsCovering: false } && fighter.Shade == BossShade.Lit, $"riacceso, il velo non copre più ({fighter.Shade})");
        expect(next is { } after && fighter.Boss.Moves[after.Move].Kind != BossMoveKind.Darkness && fighter.Darkened == 0,
            $"dopo il buio la luce torna e parte la mossa dopo ({next?.Kind} {next?.Move}, luci spente {fighter.Darkened})");
        for (var frame = 0; frame < MostFrames && fighter.IsBusy; frame++)
        {
            play.Player.PutBack(heroAt);
            await Physics(host, 1);
        }
    }

    // Ucciso: l'uscita verso la città, e chi la usa arriva in città con ciò che ha addosso.
    private static async Task Death(Node host, Main main, TestPlay play, LevelTrial trial, Enemy boss, Combatant hero, CarriedItems carried, Action<bool, string> expect)
    {
        hero.Protect(1000);
        Damage.Deal(hero, boss.Combatant, boss.Combatant.Health.Current, main.Simulation!.Events.Publish);
        var opened = await Until(host, () => trial.Level?.GetNodeOrNull("OpenBossExit") is not null, 120);
        var exit = trial.Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite))?.Spots
            .FirstOrDefault(spot => spot.Invitation() == TranslationServer.Translate(LevelTrial.BossExitKey).ToString() && spot.Marker?.Kind != LevelMarkerKind.Start);
        expect(boss.IsDying && opened && exit is not null, $"ucciso il boss si apre l'uscita (muore {boss.IsDying}, portale {opened}, invito {exit is not null})");
        var victory = play.Enemies.Points.FirstOrDefault(one => one.Name == BossPoints.Exit);
        var portal = trial.Level?.GetNodeOrNull<Node3D>("OpenBossExit");
        expect(victory.Name is not null && portal is not null && Flat(portal.GlobalPosition - victory.At) < 0.1f, $"il portale si apre al punto «portale_vittoria» ({victory.At}), è in {portal?.GlobalPosition}");
        var grates = trial.Level!.GetChildren().OfType<BossGrate>().ToList();
        expect(grates.Count == 1 && !grates[0].IsClosed, "ucciso il boss la grata dell'ingresso si riapre");
        await Seconds(host, 0.5);
        expect(grates.Count == 1 && grates[0].IsOpenCopyShown == true && grates[0].ClosedModel?.IsVisibleInTree() == false && !Stops(grates[0], play),
            $"risalita, torna la copia aperta del livello e il vano non ferma (copia aperta {grates.FirstOrDefault()?.IsOpenCopyShown})");
        var corpse = await Until(host, () => play.FindChildren("*", nameof(Node3D), true, false).OfType<Corpse>().Any(one => one.IsEnemy && one.Items.Count > 0), 600);
        expect(corpse, "il boss lascia il suo bottino nel corpo");
        if (exit is null)
        {
            return;
        }

        // Chi ha vinto raccoglie, poi esce. Uscire entro pochi secondi dalla morte lascia nel log del motore headless «Parameter "material" is null»
        // (material_get_instance_shader_parameters): un difetto aperto, proposto a parte nella nota di SNZ-40.
        await Physics(host, 15 * Engine.PhysicsTicksPerSecond);
        play.Commands.Submit("dai healing_potion 2");
        await Frames(host, 2);
        var held = carried.Inventory.Slots.Where(pile => pile is not null).Sum(pile => pile!.Quantity);
        exit.Use();
        // ND-01: dall'uscita si torna nella città vera, davanti al portale del suo altare.
        var city = trial.Floors!.Biome!.ExitTo!;
        var places = play.Places!;
        var altar = places.Map.AltarOf(city)!.Value;
        var front = places.Map.PointOf(altar.Place, altar.At);
        var there = await Until(host, () => places.Current?.Name == city && trial.Shown is null && play.Player.GlobalPosition.DistanceTo(new Vector3(front.X, front.Y, front.Z)) < 3f, 600);
        var still = carried.Inventory.Slots.Where(pile => pile is not null).Sum(pile => pile!.Quantity);
        expect(there && still == held && held > 0, $"dall'uscita si arriva in {city} davanti al portale ({front}): in {places.Current?.Name} a {play.Player.GlobalPosition}, con ciò che si ha addosso ({held} -> {still})");
    }

    // Il boss torna al suo posto, guarda verso chi gioca, che sta a metres da lui; il caso è roll. Poi aspetta che cominci la mossa.
    private static async Task Ready(Node host, TestPlay play, Enemy boss, Combatant hero, Vector3 home, Vector3 toward, float metres, double roll)
    {
        var fighter = boss.Boss!;
        boss.Roll = () => roll;
        hero.Health.Restore(hero.Health.Max);
        for (var frame = 0; frame < MostFrames && fighter.IsBusy; frame++)
        {
            await Physics(host, 1);
        }

        boss.GlobalPosition = home;
        boss.Rotation = new Vector3(0f, Mathf.Atan2(-toward.X, -toward.Z), 0f);
        var moves = fighter.Made.Moves;
        for (var frame = 0; frame < MostFrames && fighter.Made.Moves == moves; frame++)
        {
            play.Player.PutBack(home + (toward * metres));
            boss.GlobalPosition = home;
            await Physics(host, 1);
        }

        hero.Health.Restore(hero.Health.Max); // la mossa di prima può averlo colpito mentre finiva: la prova comincia a vita piena
    }

    // Chi gioca resta a metres dal boss, lungo la stessa linea, alto above sul pavimento; da from se lo dice, se no dal boss.
    private static void Hold(TestPlay play, Enemy boss, Vector3 toward, float metres, Vector3? from = null, float above = 0f)
    {
        var at = (from ?? boss.GlobalPosition) + (toward * metres);
        play.Player.PutBack(at with { Y = (from ?? boss.GlobalPosition).Y + above });
    }

    private static float Flat(Vector3 offset) => (offset with { Y = 0f }).Length();

    // Le catture per la persona (con --catture): la pianta di ogni mossa dall'alto, chi gioca in basso e il boss che guarda verso di lui.
    // Rosso il boss (il cerchio pieno dov'è alla fine, il punto vuoto dove parte), blu chi gioca; azzurro l'anello di fuoco ogni decimo di
    // secondo; giallo le luci spente dal buio; grigio il muro; il cerchio arancio è la portata della Giravolta dov'era al colpo. Un metro è 16 punti.
    private static class Picture
    {
        private const int Size = 512;
        private const float Scale = 16f;
        private static readonly List<Vector3> Boss = [];
        private static readonly List<Vector3> Player = [];
        private static readonly List<(Vector3 At, float Radius, Color Colour)> Circles = [];
        private static readonly List<(Vector3 At, Color Colour)> Dots = [];
        private static readonly List<(Vector3 From, Vector3 To)> Walls = [];
        private static Vector3 _home;
        private static Vector3 _toward;
        private static int _frames;
        private static int _lastHit;

        public static string? Folder { get; set; }

        public static void Start(Vector3 home, Vector3 toward)
        {
            (_home, _toward, _frames, _lastHit) = (home, toward, 0, -1);
            Boss.Clear();
            Player.Clear();
            Circles.Clear();
            Dots.Clear();
            Walls.Clear();
        }

        public static void Wall(Vector3 centre, Vector3 toward, float width)
        {
            var side = toward.Cross(Vector3.Up).Normalized() * (width / 2f);
            Walls.Add((centre - side, centre + side));
        }

        public static void Step(Enemy boss, TestPlay play)
        {
            if (Folder is null)
            {
                return;
            }

            _frames++;
            Boss.Add(boss.GlobalPosition);
            Player.Add(play.Player.GlobalPosition);
            if (boss.GetParent()?.GetNodeOrNull<FireRingLook>("FireRing") is { } ring && _frames % 6 == 0)
            {
                Circles.Add((ring.GlobalPosition, ring.Radius, new Color(0.45f, 0.8f, 1f)));
            }

            _lastHit = _lastHit < 0 ? boss.Caster.Pulsed.Pulses : _lastHit;
            if (boss.Boss is { } fighter && boss.Caster.Pulsed.Pulses != _lastHit && fighter.Move >= 0 && fighter.Boss.Moves[fighter.Move].Kind == BossMoveKind.Sweep)
            {
                _lastHit = boss.Caster.Pulsed.Pulses;
                Circles.Add((boss.GlobalPosition, 3.5f, new Color(1f, 0.6f, 0.2f)));
            }

            if (boss.Boss is { IsDark: true } && Dots.Count == 0)
            {
                foreach (var light in boss.GetTree().Root.FindChildren("*", nameof(Light3D), true, false).OfType<Light3D>().Where(light => light is not DirectionalLight3D && !light.Visible))
                {
                    Dots.Add((light.GlobalPosition, new Color(1f, 0.85f, 0.2f)));
                }
            }
        }

        public static void Save(string name)
        {
            if (Folder is null || Boss.Count == 0)
            {
                return;
            }

            var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
            image.Fill(new Color(0.09f, 0.08f, 0.1f));
            for (var metre = -24; metre <= 24; metre++)
            {
                var shade = metre % 5 == 0 ? new Color(0.22f, 0.2f, 0.24f) : new Color(0.14f, 0.13f, 0.16f);
                Line(image, (Right() * metre) + (_toward * -24f), (Right() * metre) + (_toward * 24f), shade, offset: true);
                Line(image, (_toward * metre) + (Right() * -24f), (_toward * metre) + (Right() * 24f), shade, offset: true);
            }

            foreach (var (from, to) in Walls)
            {
                for (var thick = -2; thick <= 2; thick++)
                {
                    Line(image, from - _home + (_toward * (thick * 0.05f)), to - _home + (_toward * (thick * 0.05f)), new Color(0.6f, 0.6f, 0.6f), offset: true);
                }
            }

            foreach (var (at, radius, colour) in Circles)
            {
                Circle(image, at, radius, colour);
            }

            foreach (var (at, colour) in Dots)
            {
                Disc(image, at, 4, colour);
            }

            for (var index = 0; index < Boss.Count; index++)
            {
                Disc(image, Player[index], 1, new Color(0.35f, 0.55f, 1f));
                Disc(image, Boss[index], 1, new Color(0.95f, 0.25f, 0.2f));
            }

            Circle(image, Boss[0], 0.4f, new Color(0.95f, 0.25f, 0.2f));
            Disc(image, Boss[^1], 6, new Color(0.95f, 0.25f, 0.2f));
            Disc(image, Player[^1], 5, new Color(0.35f, 0.55f, 1f));
            Directory.CreateDirectory(Folder);
            image.SavePng(Path.Combine(Folder, name + ".png"));
        }

        private static Vector3 Right() => _toward.Cross(Vector3.Up).Normalized();

        private static Vector2I Pixel(Vector3 at, bool offset = false)
        {
            var from = offset ? at : at - _home;
            return new Vector2I((int)((Size / 2f) + (from.Dot(Right()) * Scale)), (int)((Size / 2f) - (from.Dot(_toward) * Scale) + (Size / 4f)));
        }

        private static void Put(Image image, Vector2I at, Color colour)
        {
            if (at.X >= 0 && at.Y >= 0 && at.X < Size && at.Y < Size)
            {
                image.SetPixelv(at, colour);
            }
        }

        private static void Disc(Image image, Vector3 at, int radius, Color colour)
        {
            var centre = Pixel(at);
            for (var y = -radius; y <= radius; y++)
            {
                for (var x = -radius; x <= radius; x++)
                {
                    if ((x * x) + (y * y) <= radius * radius)
                    {
                        Put(image, centre + new Vector2I(x, y), colour);
                    }
                }
            }
        }

        private static void Circle(Image image, Vector3 at, float metres, Color colour)
        {
            var steps = Math.Max(24, (int)(metres * Scale * 7));
            for (var step = 0; step < steps; step++)
            {
                var angle = Mathf.Tau * step / steps;
                Put(image, Pixel(at + new Vector3(Mathf.Cos(angle) * metres, 0f, Mathf.Sin(angle) * metres)), colour);
            }
        }

        private static void Line(Image image, Vector3 from, Vector3 to, Color colour, bool offset)
        {
            var steps = (int)(from.DistanceTo(to) * Scale) + 1;
            for (var step = 0; step <= steps; step++)
            {
                Put(image, Pixel(from.Lerp(to, step / (float)steps), offset), colour);
            }
        }
    }

    private static async Task<bool> Until(Node host, Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
        {
            await Frames(host, 1);
        }

        return condition();
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static Task Seconds(Node host, double seconds) => Physics(host, (int)Math.Ceiling(seconds * Engine.PhysicsTicksPerSecond));

    private static async Task Physics(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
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
