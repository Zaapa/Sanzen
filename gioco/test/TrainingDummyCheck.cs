using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del manichino d'allenamento (SNZ-134), nel campo base vero e senza i comandi di prova: c'è, si colpisce con le regole
/// di tutti, si piega dalla parte giusta e riparte dalla posa in cui si trova, perde paglia, non muore, non dà niente, ferma chi
/// cammina, dondola solo se si vede da vicino e se no non costa; un altro si mette con una riga del <c>.livello</c>.
/// </summary>
public sealed class TrainingDummyCheck
{
    private const string Camp = "campo_base";
    private const string Line = "manichino_allenamento 10.6 0 21 270";
    private static readonly Vector3 At = new(10.6f, 0f, 21f);

    private readonly Node _host;
    private readonly List<string> _failures = [];
    private readonly Main _main;

    private TrainingDummyCheck(Node host, Main main) => (_host, _main) = (host, main);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private LevelPlace Level => Play.Places!.Level!;

    private CombatState Fighters => _main.Simulation!.State.Combat;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var campaigns = Path.Combine(SaveLocation.FromCommandLine() ?? throw new InvalidOperationException("la prova vuole la cartella dei salvataggi"), CampaignStore.CampaignsDirectory);
        Delete(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = false;
        main.LevelSource = [.. LevelFiles.ReadAll().Select(file => file.File == "citta/citta.livello"
            ? (file.File, file.Text.Replace("\ncopie\n", "\ncopie\nmanichino_allenamento 30 0 32.5 0\nmanichino_allenamento 34 0 32.5 90\n", StringComparison.Ordinal)) : file)];
        host.AddChild(main);
        var check = new TrainingDummyCheck(host, main);
        try
        {
            await check.Everything();
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            Delete(campaigns);
        }

        return check._failures;
    }

    private async Task Everything()
    {
        await Process(1);
        var content = _main.Simulation!.Content;
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id,
            content.Classes.All.First(definition => definition.ShowsWeapon && definition.BasicAttack is not null).Id, content.Jobs.All[0].Id, _main.Places.BaseCamp);
        var created = NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), content), content, Guid.NewGuid(), "Prova manichino", character, "test", DateTimeOffset.Now).Value;
        _main.EnterCampaign(created, character.CharacterId);
        await Physics(30);

        var dummies = Level.GetChildren().OfType<TrainingDummy>().ToList();
        Expect(dummies.Count == 1, $"nel campo base ce ne sono {dummies.Count}, atteso uno («{Line}»)");
        if (dummies.Count != 1)
        {
            return;
        }

        var dummy = dummies[0];
        Expect(dummy.Position.DistanceTo(At) < 0.01f && dummy.Combatant is not null && Fighters.All.Contains(dummy.Combatant), $"sta in {dummy.Position}, atteso {At}, e combatte: {dummy.Combatant is not null}");
        Expect(Fighters.All.All(fighter => fighter.Team != CombatTeam.Enemies) && Play.Dummy is null, "conta come un nemico");
        Expect(dummy.FindChildren("*", nameof(Label3D), true, false).Count == 0, "ha una scritta sopra");
        IsAtRest(dummy, "appena arrivati");
        var progress = _main.Simulation.State.Progression.ProgressOf(character.CharacterId);

        foreach (var (side, from) in new[] { (HitSide.Front, Vector3.Right), (HitSide.Back, Vector3.Left), (HitSide.Left, Vector3.Forward), (HitSide.Right, Vector3.Back) })
        {
            await EverySideBendsAway(dummy, side, from);
        }

        await BlowsInARowDoNotJump(dummy);
        await ItSwaysOnlyWhenSeenFromNear(dummy);
        await WhatIsOutOfReachIsNotHit(dummy);
        await ItNeverDies(dummy);
        Expect(_main.Simulation.State.Progression.ProgressOf(character.CharacterId) == progress, "colpirlo dà esperienza");
        var saved = _main.SaveCampaign().Value;
        Expect(saved.Characters.Count == 1 && saved.Characters[0].JobExperience == progress.JobExperience, "colpirlo cambia la partita salvata");
        await ItStopsWhoWalks();

        // In città due, messi con due righe; e tornando al campo c'è ancora.
        await GoTo("citta", new Vector3(32f, 0f, 35f));
        var there = Level.GetChildren().OfType<TrainingDummy>().ToList();
        Expect(there.Count == 2 && there.All(other => other.Combatant is not null) && Fighters.All.Where(fighter => !IsGathering(fighter)).Select(fighter => fighter.Id).Distinct().Count() == 4, $"con due righe nella città ce ne sono {there.Count}");
        if (there.Count == 2)
        {
            await Strike(there[1], Vector3.Back);
            Expect(there[1].Hits == 1 && there[0].Hits == 0, $"in città, colpito il secondo, reagiscono {there[0].Hits} e {there[1].Hits}");
        }

        var before = dummy.Hits;
        await GoTo(Camp, At + new Vector3(2f, 0f, 0f));
        await Strike(dummy, Vector3.Right);
        Expect(dummy.Hits == before + 1, "tornando al campo non si colpisce più");
    }

    private async Task EverySideBendsAway(TrainingDummy dummy, HitSide side, Vector3 from)
    {
        var hits = dummy.Hits;
        var health = dummy.Combatant!.Health.Current;
        var landed = new List<Core.Events.CombatantDamaged>();
        _main.GameEvents.BlowLanded += landed.Add;
        await Strike(dummy, from);
        _main.GameEvents.BlowLanded -= landed.Add;
        // SNZ-252: sopra di lui si legge il danno vero del colpo, non 0.
        var shown = landed.Count == 1 ? DamageNumber.Of(landed[0], dummy.Combatant!.Team) : default;
        Expect(landed.Count == 1 && landed[0].Amount > 0 && shown.Kind == DamageNumberKind.EnemyDamage && shown.Value == landed[0].Amount, $"il numero sul manichino: {landed.Count} colpi, danno {(landed.Count == 1 ? landed[0].Amount : -1)}");
        Expect(dummy.Hits == hits + 1 && dummy.LastSide == side, $"colpito da {from} reagisce {dummy.Hits - hits} volte, dalla parte {dummy.LastSide} e non {side}");
        Expect(dummy.Combatant.Health.Current == health, "colpito perde vita");
        Expect(dummy.Straw.Count is > 0 and <= 10, $"volano {dummy.Straw.Count} fili");
        for (var index = 0; index < dummy.Straw.Count; index++)
        {
            var away = dummy.Straw.PlaceOf(index) - dummy.GlobalPosition;
            Expect(away.Dot(from) > 0f && away.Length() < 1.8f && away.Y > 0.5f, $"colpito da {from}, un filo nasce in {away}");
        }

        var farthest = 0f;
        for (var frame = 0; frame < 20; frame++)
        {
            await Process(1);
            farthest = Math.Min(farthest, Lean(dummy).Dot(from));
        }

        Expect(farthest < -0.05f, $"colpito da {from} la cima non va dall'altra parte: {farthest:0.000} m");
        var weapon = Play.PlayerCombat.IsWeaponDrawn;
        Expect(weapon, "colpendolo l'arma non resta estratta");
        await UntilStill(dummy);
        IsAtRest(dummy, $"dopo un colpo da {from}");
    }

    // Anche dalla stessa parte: il secondo ricomincia, e la posa non salta.
    private async Task BlowsInARowDoNotJump(TrainingDummy dummy)
    {
        foreach (var second in new[] { Vector3.Right, Vector3.Back })
        {
            dummy.Hit(dummy.GlobalPosition + Vector3.Right);
            while (dummy.Animation.CurrentAnimationPosition < 0.1)
            {
                await Process(1);
            }

            var bent = Lean(dummy);
            dummy.Hit(dummy.GlobalPosition + second);
            var restarted = dummy.Animation.CurrentAnimationPosition;
            dummy.Animation.Advance(0.001);
            Expect(bent.Length() > 0.03f && Lean(dummy).DistanceTo(bent) < 0.01f, $"un colpo da {second} a metà del primo fa saltare la posa di {Lean(dummy).DistanceTo(bent):0.000} m (era piegato di {bent.Length():0.000})");
            Expect(restarted < 0.02, $"un colpo da {second} a metà del primo non ricomincia: è a {restarted:0.000} s");
            await UntilStill(dummy);
            IsAtRest(dummy, "dopo due colpi di fila");
        }
    }

    // Senza finestra il motore non dice che cosa è sullo schermo: lo dice la prova.
    private async Task ItSwaysOnlyWhenSeenFromNear(TrainingDummy dummy)
    {
        var screen = dummy.GetNode("OnScreen");
        Play.Player.PutBack(dummy.GlobalPosition + new Vector3(3f, 0f, 0f));
        await Physics(10);
        screen.EmitSignal(VisibleOnScreenNotifier3D.SignalName.ScreenEntered);
        await Process(2);
        Expect(IsSwaying(), $"da vicino e sullo schermo non dondola («{dummy.Animation.CurrentAnimation}»)");
        var farthest = 0f;
        for (var frame = 0; frame < 90; frame++)
        {
            await Process(1);
            farthest = Math.Max(farthest, Lean(dummy).Length());
        }

        Expect(farthest is > 0.003f and < 0.05f, $"il dondolio sposta la testa di {farthest:0.000} m");
        dummy._Process(0.001);
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 1000; frame++)
        {
            dummy._Process(0.001);
        }

        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Expect(bytes == 0, $"mille fotogrammi del dondolio allocano {bytes} byte");

        // Un colpo parte dalla posa del dondolio, e alla fine ci si torna senza salti.
        var bent = Lean(dummy);
        dummy.Hit(dummy.GlobalPosition + Vector3.Right);
        dummy.Animation.Advance(0.001);
        Expect(Lean(dummy).DistanceTo(bent) < 0.01f, $"un colpo mentre dondola fa saltare la posa di {Lean(dummy).DistanceTo(bent):0.000} m");
        for (var frame = 0; frame < 300 && !IsSwaying(); frame++)
        {
            bent = Lean(dummy);
            await Process(1);
        }

        Expect(IsSwaying() && Lean(dummy).DistanceTo(bent) < 0.01f, $"dopo un colpo non torna a dondolare, o salta di {Lean(dummy).DistanceTo(bent):0.000} m");

        Play.Player.PutBack(dummy.GlobalPosition + new Vector3(30f, 0f, 30f));
        await Physics(10);
        await Process(2);
        Expect(!dummy.Animation.IsPlaying(), "da lontano dondola ancora");
        Play.Player.PutBack(dummy.GlobalPosition + new Vector3(3f, 0f, 0f));
        await Physics(10);
        await Process(2);
        Expect(IsSwaying(), "tornando vicino non dondola più");
        screen.EmitSignal(VisibleOnScreenNotifier3D.SignalName.ScreenExited);
        Expect(!dummy.Animation.IsPlaying() && !dummy.IsProcessing(), "fuori dallo schermo costa ancora");

        // Colpito fuori dallo schermo finisce e resta fermo.
        dummy.Hit(dummy.GlobalPosition + Vector3.Right);
        await UntilStill(dummy);
        IsAtRest(dummy, "fuori dallo schermo, dopo un colpo");

        bool IsSwaying() => dummy.Animation.IsPlaying() && dummy.Animation.CurrentAnimation == "idle";
    }

    private async Task WhatIsOutOfReachIsNotHit(TrainingDummy dummy)
    {
        var hits = dummy.Hits;
        await Strike(dummy, Vector3.Right, distance: 4f);
        Expect(dummy.Hits == hits, "si colpisce da 4 m");
        await Strike(dummy, Vector3.Right, turned: Mathf.Pi);
        Expect(dummy.Hits == hits, "si colpisce voltandogli le spalle");
        var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.CameraLayer, CollisionMask = 0 };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.1f, 6f, 6f) } });
        Level.AddChild(wall);
        wall.Position = At + new Vector3(0.65f, 0f, 0f);
        await Strike(dummy, Vector3.Right);
        Expect(dummy.Hits == hits, "si colpisce attraverso un muro");
        wall.Free();
        await Strike(dummy, Vector3.Right);
        Expect(dummy.Hits == hits + 1, "tolto il muro non si colpisce");
    }

    private async Task ItNeverDies(TrainingDummy dummy)
    {
        var kills = 0;
        void Count(Core.Events.EnemyKilled kill) => kills++;
        _main.GameEvents.EnemyKilled += Count;
        for (var blow = 0; blow < 60; blow++)
        {
            Fighters.Tick(10);
            Play.PlayerCombat.Attack();
        }

        _main.GameEvents.EnemyKilled -= Count;
        await UntilLanded(dummy);
        Expect(kills == 0 && dummy.Combatant is { Health.IsDead: false }, $"dopo 60 colpi: {kills} uccisioni, morto {dummy.Combatant?.Health.IsDead}");
        Expect(dummy.Straw.Count <= dummy.Straw.Most, $"{dummy.Straw.Count} fili insieme");

        // ARCHITETTURA §9.2: mentre la paglia vola nessun fotogramma crea memoria.
        var straw = dummy.Straw;
        straw._Process(0.001);
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            straw._Process(0.001);
        }

        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Expect(bytes == 0 && straw.Count > 0, $"cento fotogrammi con {straw.Count} fili allocano {bytes} byte");
        await UntilStill(dummy);
        IsAtRest(dummy, "dopo 60 colpi");
    }

    private async Task ItStopsWhoWalks()
    {
        Play.Player.PutBack(Level.ToGlobal(At + new Vector3(2.5f, 0f, 0f)));
        Play.Camera.SetLook(Mathf.Pi / 2f, 0f);
        await Physics(5);
        Input.ActionPress("move_up");
        await Physics(60);
        Input.ActionRelease("move_up");
        var near = Level.ToLocal(Play.Player.GlobalPosition) - At;
        Expect(near.X is > 0.7f and < 1.1f && Math.Abs(near.Y) < 0.1f, $"camminandogli contro ci si ferma a {near}");
        Input.ActionPress("move_down");
        await Physics(30);
        Input.ActionRelease("move_down");
        Expect((Level.ToLocal(Play.Player.GlobalPosition) - At).X > near.X + 0.5f, "dopo averlo toccato non ci si stacca");
    }

    private void IsAtRest(TrainingDummy dummy, string when)
    {
        Expect(!dummy.Animation.IsPlaying() && !dummy.IsProcessing() && !dummy.IsPhysicsProcessing() && !dummy.Straw.IsProcessing() && dummy.Straw.Count == 0,
            $"{when} a riposo costa: animazione {dummy.Animation.IsPlaying()}, paglia {dummy.Straw.IsProcessing()} ({dummy.Straw.Count})");
        Expect(Lean(dummy).Length() < 0.002f, $"{when} resta piegato di {Lean(dummy).Length():0.000} m");
    }

    // Il colpo vero, col mirino: da «distance» metri, guardandolo o girati di «turned».
    private async Task Strike(TrainingDummy dummy, Vector3 from, float distance = 1.2f, float turned = 0f)
    {
        Play.Player.PutBack(dummy.GlobalPosition + (from * distance));
        Play.Camera.SetLook(Mathf.Atan2(from.X, from.Z) + turned, 0f);
        await Physics(4);
        await Process(1);
        Fighters.Tick(10);
        var hits = dummy.Hits;
        Expect(Play.PlayerCombat.Attack() is { IsSuccess: true }, $"da {from} a {distance} m l'attacco non parte");
        Expect(dummy.Hits == hits, "reagisce prima che la lama arrivi");
        await UntilLanded(dummy);
        await Physics(2);
    }

    // Il colpo si vede quando la lama arriva, entro mezzo secondo; chi non è colpito non aspetta niente.
    private async Task UntilLanded(TrainingDummy dummy)
    {
        for (var frame = 0; frame < 120 && IsComing(); frame++)
        {
            await Process(1);
        }

        Expect(!IsComing(), "il colpo sul manichino non arriva mai");

        bool IsComing() => _main.GameEvents.IsBlowComing?.Invoke(dummy.Combatant!.Id) == true;
    }

    // I distruttibili della raccolta (SNZ-34) combattono anche loro, dalla parte degli oggetti: qui non contano.
    private bool IsGathering(Combatant fighter) => _main.Gathering.Looks.Keys.Any(key => Sanzen.Core.Rules.World.GatheringSpots.CombatantIdOf(key) == fighter.Id);

    private async Task GoTo(string place, Vector3 at)
    {
        var to = Play.Places!.Map.PointOf(place, new System.Numerics.Vector3(at.X, at.Y, at.Z));
        Play.Player.PutBack(new Vector3(to.X, to.Y, to.Z));
        await Physics(40);
        Expect(Play.Places.Current?.Name == place, $"non si è in {place}");
    }

    private async Task UntilStill(TrainingDummy dummy)
    {
        for (var frame = 0; frame < 400 && (dummy.Animation.IsPlaying() || dummy.Straw.IsProcessing()); frame++)
        {
            await Process(1);
        }
    }

    // Quanto la testa è spostata da dove sta a riposo, nel mondo.
    private static Vector3 Lean(TrainingDummy dummy)
    {
        var skeleton = dummy.GetNode<Skeleton3D>("Model/Skeleton3D");
        var head = skeleton.FindBone("dummy_head");
        return skeleton.GlobalBasis * (skeleton.GetBoneGlobalPose(head).Origin - skeleton.GetBoneGlobalRest(head).Origin);
    }

    private async Task Physics(int count)
    {
        for (var step = 0; step < count; step++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private async Task Process(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"manichino: {failure}");
        }
    }

    private static void Delete(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
