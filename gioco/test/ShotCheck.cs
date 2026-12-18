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
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Targeting;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della forma <c>projectile</c> (SNZ-20), dalla scena principale coi dati veri e la cartella di prova: con la classe il cui attacco
/// base è un tiro, premendo l'attacco e rilasciandolo subito non parte niente; tenendolo la corda si tende, e rilasciandolo parte una freccia
/// sola che vola verso il mirino, toglie vita al nemico di prova una volta e ci resta piantata; voltati dall'altra parte la freccia non lo tocca;
/// un muro fra chi tira e il nemico la ferma senza colpo, e un compagno sulla traiettoria non la ferma.
/// La classe si sceglie dai registri: nessun ID scritto qui.
/// </summary>
public static class ShotCheck
{
    private const string CampaignName = "Prova SNZ-20";
    private const string AttackAction = "attack";
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"tiro: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Shoot(host, main, failures);
        }
        finally
        {
            Input.ActionRelease(AttackAction);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Shoot(Node host, Main main, List<string> failures)
    {
        var content = main.Simulation!.Content;
        var shooter = content.Classes.All.FirstOrDefault(definition => definition.BasicAttack is { } attack && content.Abilities.Get(attack).Targeting.Projectile is not null);
        if (shooter is null)
        {
            failures.Add("tiro: i dati non hanno una classe il cui attacco base è un tiro");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, shooter.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 1);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay testPlay || testPlay.PlayerCombat.Combatant is null || testPlay.Dummy?.Combatant is not { } enemy)
        {
            failures.Add("tiro: con «Continua» la scena di prova non ha il personaggio che combatte o il nemico di prova");
            return;
        }

        var dummy = testPlay.Dummy!;
        var body = testPlay.Player;
        var combat = testPlay.PlayerCombat;
        body.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 0f, 8f);
        await Physics(host, 2);
        await Aim(host, testPlay, dummy, 0f);

        // 1. Premuto e lasciato subito: la corda non è tesa, e non parte niente.
        var full = enemy.Health.Current;
        Input.ActionPress(AttackAction);
        await Physics(host, 4);
        var aiming = combat.IsAiming;
        Input.ActionRelease(AttackAction);
        await Physics(host, 30);
        if (!aiming || Shots(main).Count != 0 || enemy.Health.Current != full || combat.LastShot is not null)
        {
            failures.Add($"tiro: premuto e lasciato subito (mirava {aiming}) partono {Shots(main).Count} frecce e la vita va da {full} a {enemy.Health.Current}: attese nessuna freccia e la vita di prima");
        }

        // 2. Tenuto fino alla corda tesa, poi rilasciato: una freccia sola, che toglie vita una volta e resta piantata nel nemico.
        await Aim(host, testPlay, dummy, 0f);
        Input.ActionPress(AttackAction);
        await Physics(host, 180);
        var bow = body.GetChildren().OfType<BowAim>().FirstOrDefault();
        var charge = bow?.Charge ?? 0f;
        Input.ActionRelease(AttackAction);
        var before = enemy.Health.Current;
        await Until(host, () => enemy.Health.Current < before, 120);
        var afterHit = enemy.Health.Current;
        await Physics(host, 60);
        var shots = Shots(main);
        if (charge < 0.99f || combat.LastShot is not { IsSuccess: true } || afterHit >= before)
        {
            failures.Add($"tiro: tenuto, la carica arriva a {charge:0.00} e il tiro (riuscito {combat.LastShot?.IsSuccess}) porta la vita del nemico da {before} a {afterHit}");
        }

        if (enemy.Health.Current != afterHit || shots.Count != 1 || shots[0] is not { HasHit: true, IsStopped: true } || !dummy.IsAncestorOf(shots[0]))
        {
            failures.Add($"tiro: dopo il colpo la vita va da {afterHit} a {enemy.Health.Current}, le frecce sono {shots.Count}, la prima ha colpito {shots.FirstOrDefault()?.HasHit}, è ferma {shots.FirstOrDefault()?.IsStopped}, piantata nel nemico {shots.Count > 0 && dummy.IsAncestorOf(shots[0])}: attese una freccia ferma nel nemico e un colpo solo");
        }

        // SNZ-358: dopo il tiro l'arco resta in mano, pronto al tiro dopo; dietro la schiena lo rimette solo il tasto.
        if (!combat.IsWeaponDrawn || body.Animator.Motion?.IsWeaponInHand != true)
        {
            failures.Add($"tiro: un secondo dopo il tiro l'arma è estratta {combat.IsWeaponDrawn} e in mano {body.Animator.Motion?.IsWeaponInHand}: atteso l'arco ancora in mano");
        }

        // 3. Voltati dall'altra parte: la freccia parte e non lo tocca.
        main.Simulation.Tick(new SimTick(0, 60));
        await Aim(host, testPlay, dummy, Mathf.Pi);
        var away = enemy.Health.Current;
        Input.ActionPress(AttackAction);
        await Physics(host, 120);
        Input.ActionRelease(AttackAction);
        await Physics(host, 90);
        if (combat.LastShot is not { IsSuccess: true } || enemy.Health.Current != away || Shots(main).Count(shot => !shot.HasHit) != 1)
        {
            failures.Add($"tiro: voltati dall'altra parte il tiro (riuscito {combat.LastShot?.IsSuccess}) porta la vita da {away} a {enemy.Health.Current}, con {Shots(main).Count(shot => !shot.HasHit)} frecce a vuoto");
        }

        // 4. Un muro fra chi tira e il nemico (un pezzo che ferma la camera, come i muri del livello): la freccia si ferma sul muro, senza colpo.
        var wall = new StaticBody3D { Name = "ShotWall", CollisionLayer = ThirdPersonCamera.CameraLayer, CollisionMask = 0 };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 4f, 0.3f) } });
        main.World.AddChild(wall);
        wall.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 1.5f, 4f);
        try
        {
            var walled = await ShootAgain(host, main, testPlay, dummy);
            if (combat.LastShot is not { IsSuccess: true } || enemy.Health.Current != walled.Health || walled.Shot is not { HasHit: false, IsStopped: true } shot || dummy.IsAncestorOf(shot)
                || shot.GlobalPosition.Z < wall.GlobalPosition.Z - 0.5f)
            {
                failures.Add($"tiro: col muro in mezzo il tiro (riuscito {combat.LastShot?.IsSuccess}) porta la vita da {walled.Health} a {enemy.Health.Current}; la freccia ha colpito {walled.Shot?.HasHit}, è ferma {walled.Shot?.IsStopped} a z {walled.Shot?.GlobalPosition.Z:0.00} (il muro è a z {wall.GlobalPosition.Z:0.00}): attese la vita di prima e la freccia ferma sul muro");
            }
        }
        finally
        {
            main.World.RemoveChild(wall);
            wall.Free();
        }

        // 5. Un compagno sulla traiettoria: la freccia lo attraversa e colpisce il nemico dietro di lui.
        var companion = GameScenes.Instantiate<PlayerAvatar>(AvatarScene);
        main.World.AddChild(companion);
        companion.Animator.SetSpeeds(ProvisionalParameters.LoadMovement().Value);
        var friend = new Combatant(Guid.NewGuid(), CombatTeam.Players, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 100 }));
        companion.GetNode<Hurtbox>("Hurtbox").Combatant = friend;
        companion.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 0f, 4f);
        try
        {
            var crossed = await ShootAgain(host, main, testPlay, dummy);
            if (combat.LastShot is not { IsSuccess: true } || enemy.Health.Current >= crossed.Health || friend.Health.Current != friend.Health.Max || crossed.Shot is not { HasHit: true } shot || !dummy.IsAncestorOf(shot))
            {
                failures.Add($"tiro: col compagno in mezzo il tiro (riuscito {combat.LastShot?.IsSuccess}) porta la vita del nemico da {crossed.Health} a {enemy.Health.Current} e quella del compagno a {friend.Health.Current}/{friend.Health.Max}; la freccia ha colpito {crossed.Shot?.HasHit}, piantata nel nemico {crossed.Shot is { } arrow && dummy.IsAncestorOf(arrow)}: attese la freccia nel nemico e il compagno intatto");
            }
        }
        finally
        {
            main.World.RemoveChild(companion);
            companion.Free();
        }

        // 6. Rilasciato dopo una carica breve, sotto il minimo dei parametri, e a metà carica (SNZ-224): la freccia parte subito, col minimo dei parametri
        // la prima, con la carica che c'è la seconda; non aspetta la corda tesa.
        var least = (float)content.Parameters.Combat.LeastCharge;
        var (shortCharge, shortFired, shortDraw, shortOk) = await ShootAt(host, main, testPlay, dummy, 0.05f);
        if (shortCharge is < 0.05f or >= 0.2f || !shortOk || shortFired != 1 || Math.Abs(shortDraw - least) > 0.001f)
        {
            failures.Add($"tiro: rilasciato a carica {shortCharge:0.00} il tiro (riuscito {shortOk}) fa partire {shortFired} frecce con carica {shortDraw:0.00}: attesa una freccia subito, col minimo dei parametri ({least:0.00})");
        }

        var (halfCharge, halfFired, halfDraw, halfOk) = await ShootAt(host, main, testPlay, dummy, 0.45f);
        if (halfCharge is < 0.45f or >= 0.9f || !halfOk || halfFired != 1 || halfDraw < halfCharge - 0.05f || halfDraw >= 0.9f)
        {
            failures.Add($"tiro: rilasciato a carica {halfCharge:0.00} il tiro (riuscito {halfOk}) fa partire {halfFired} frecce con carica {halfDraw:0.00}: attesa una freccia subito, con la carica che c'era");
        }
    }

    /// <summary>
    /// Passata la ricarica, mira al nemico, tende finché la carica arriva a <paramref name="until"/> e rilascia: la carica al rilascio, le frecce
    /// nuove partite entro mezzo secondo, la carica con cui sono partite e se il tiro è riuscito.
    /// </summary>
    private static async Task<(float Charge, int Fired, float Draw, bool Succeeded)> ShootAt(Node host, Main main, TestPlay testPlay, Node3D dummy, float until)
    {
        main.Simulation!.Tick(new SimTick(0, 60));
        var combat = testPlay.PlayerCombat;
        var known = Shots(main).ToHashSet();
        await Aim(host, testPlay, dummy, 0f);
        Input.ActionPress(AttackAction);
        var bow = testPlay.Player.GetChildren().OfType<BowAim>().FirstOrDefault();
        await Until(host, () => (bow?.Charge ?? 0f) >= until, 240);
        var charge = bow?.Charge ?? 0f;
        Input.ActionRelease(AttackAction);
        await Until(host, () => Shots(main).Any(shot => !known.Contains(shot)), 30);
        return (charge, Shots(main).Count(shot => !known.Contains(shot)), combat.Caster.LastDraw, combat.LastShot is { IsSuccess: true });
    }

    /// <summary>
    /// Passata la ricarica, mira al nemico, tende fino alla corda tesa e rilascia: la vita del nemico prima del tiro e la freccia nuova, quando ha
    /// finito di volare (o null se non ne è partita una sola).
    /// </summary>
    private static async Task<(int Health, ProjectileShot? Shot)> ShootAgain(Node host, Main main, TestPlay testPlay, Node3D dummy)
    {
        main.Simulation!.Tick(new SimTick(0, 60));
        var enemy = testPlay.Dummy!.Combatant!;
        var known = Shots(main).ToHashSet();
        await Aim(host, testPlay, dummy, 0f);
        var health = enemy.Health.Current;
        Input.ActionPress(AttackAction);
        await Physics(host, 120);
        Input.ActionRelease(AttackAction);
        await Until(host, () => Shots(main).Where(shot => !known.Contains(shot)).ToList() is [{ IsStopped: true }], 120);
        await Physics(host, 10);
        var fresh = Shots(main).Where(shot => !known.Contains(shot)).ToList();
        return (health, fresh.Count == 1 ? fresh[0] : null);
    }

    /// <summary>Gira la vista verso <paramref name="yaw"/>, inclinata verso il centro del nemico, e aspetta che la camera ci arrivi.</summary>
    private static async Task Aim(Node host, TestPlay testPlay, Node3D dummy, float yaw)
    {
        var camera = testPlay.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        var center = dummy.GetNode<Hurtbox>("Hurtbox").Center;
        for (var pass = 0; pass < 3; pass++)
        {
            var offset = center - camera.GlobalPosition;
            var pitch = Mathf.Atan2(offset.Y, new Vector2(offset.X, offset.Z).Length());
            camera.SetLook(yaw, yaw == 0f ? pitch : 0f);
            await Physics(host, 4);
        }
    }

    private static List<ProjectileShot> Shots(Main main) => Descendants(main.World).OfType<ProjectileShot>().ToList();

    private static IEnumerable<Node> Descendants(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            yield return child;
            foreach (var deeper in Descendants(child))
            {
                yield return deeper;
            }
        }
    }

    private static async Task Physics(Node host, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static async Task Until(Node host, Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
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
