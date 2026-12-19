using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei colpi con la spada, dalla scena principale: la vita del nemico cala al clic, e i segni su di lui, le schegge, la fermata e il colpo di
/// camera arrivano con la lama; a vuoto c'è solo la scia; i tre colpi si seguono, e la pedina di un compagno mostra gli stessi dagli stessi messaggi.
/// Il tempo si passa a mano. La posa si prova senza motore, nel livello 1.
/// </summary>
public sealed class StrikeCheck
{
    private const string CampaignName = "Prova dei colpi";
    private const float Frame = 1f / 60f;
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";

    private readonly List<string> _failures = [];

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var check = new StrikeCheck();
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["colpi: la prova non ha la cartella di prova"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        Clear(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        try
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            await check.Strike(host, main);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            Clear(campaigns);
        }

        return check._failures;
    }

    private async Task Strike(Node host, Main main)
    {
        var content = main.Simulation!.Content;
        var warrior = content.Classes.All.First(definition => definition is { ShowsWeapon: true, BasicAttack: not null });
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now).Value, content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, warrior.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);

        // SNZ-352: la spada si ha addosso solo dove la classe vale; la partita comincia al campo base, e qui la prova la dà ovunque.
        main.World.GetChild<TestPlay>(0).ClassKitAt = _ => true;
        for (var frame = 0; frame < 10; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        var play = main.World.GetChild<TestPlay>(0);
        var (player, dummy, animator) = (play.Player, play.Dummy!, play.Player.Animator);
        var effects = player.GetNode<StrikeEffects>(StrikeEffects.NodeName);
        var blows = play.GetNode<BlowShow>(BlowShow.NodeName);
        var camera = play.Camera;
        foreach (var node in new Node[] { animator, effects, effects.Trail, effects.Shards, blows })
        {
            node.SetProcess(false);
        }

        var avatar = GameScenes.Instantiate<PlayerAvatar>(AvatarScene);
        host.AddChild(avatar);
        avatar.Position = new Vector3(0f, 0f, 60f);
        main.Wardrobe!.Outfits.Wear(avatar.GetNode<ModularRig>("Body"), warrior.Id.Value);
        avatar.Animator.SetProcess(false);
        avatar.Animator._Process(Frame);

        void Pass()
        {
            animator._Process(Frame);
            avatar.Animator._Process(Frame);
            blows._Process(Frame);
            camera._Process(Frame);
            effects._Process(Frame);
            effects.Trail._Process(Frame);
            effects.Shards._Process(Frame);
        }

        var enemy = dummy.Combatant!;
        var seen = new List<string>();
        var parameters = content.Parameters.Combat;

        // Il primo è quello d'estrazione; poi la fila. L'ultimo va a vuoto.
        foreach (var (expected, isAhead) in new[] { ("attack_draw", true), ("attack", true), ("attack_2", true), ("attack_3", true), ("attack", false) })
        {
            enemy.Health.Restore(enemy.Health.Max);
            player.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 0f, 1.2f);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            camera.SetLook(isAhead ? 0f : Mathf.Pi, 0f);
            for (var frame = 0; frame < 3; frame++)
            {
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            main.Simulation.Tick(new SimTick(0, 60));
            var (health, flashes, landed) = (enemy.Health.Current, dummy.HitFlash.Hits, effects.Landed);
            play.PlayerCombat.Attack();
            avatar.ShowAbility(warrior.BasicAttack!.Value);
            seen.Add(animator.Motion!.Hit ?? "-");
            Expect(avatar.Animator.Motion!.Hit == animator.Motion.Hit, $"il compagno vede «{avatar.Animator.Motion.Hit}», e chi colpisce «{animator.Motion.Hit}»");
            Expect(enemy.Health.Current < health == isAhead, $"{expected}: la vita del nemico non cambia al clic ({health} → {enemy.Health.Current})");

            var contact = animator.Motion.SecondsToContact ?? 0f;
            var (arrived, kick, trail, shards, still, before) = (-1f, 0f, 0, 0, 0, animator.Motion.SecondsToContact ?? 0f);
            for (var time = Frame; time < 0.7f; time += Frame) // finché le schegge di questo sono sparite
            {
                Pass();
                trail = Math.Max(trail, effects.Trail.Count);
                shards = Math.Max(shards, effects.Shards.Count);
                kick = Math.Max(kick, camera.Kicked.Length());
                arrived = arrived < 0f && dummy.HitFlash.Hits > flashes ? time : arrived;
                var left = animator.Motion.SecondsToContact ?? 0f;
                still += before - left < Frame * 0.5f ? 1 : 0;
                before = left;
            }

            GD.Print($"[test-game] colpi: {expected}{(isAhead ? "" : " a vuoto")}: la lama arriva a {contact:0.000} s, il lampo a {arrived:0.000}, scia di {trail} cubetti, {shards} schegge, posa ferma per {still} fotogrammi, camera {Mathf.RadToDeg(kick):0.00}°");
            Expect(trail > 40, $"{expected}: la scia ha solo {trail} cubetti");
            if (isAhead)
            {
                Expect(dummy.HitFlash.Hits == flashes + 1 && effects.Landed == landed + 1 && shards >= Mathf.FloorToInt(effects.Splinters * effects.Shards.Share), $"{expected}: andato a segno, {dummy.HitFlash.Hits - flashes} lampi e {shards} schegge");
                Expect(arrived >= contact - 0.001f && arrived < contact + (2f * Frame), $"{expected}: il lampo arriva a {arrived:0.000} s e la lama a {contact:0.000}");
                var pause = (expected == "attack_3" ? parameters.HeavyHitStopSeconds : parameters.HitStopSeconds) / Frame;
                Expect(Math.Abs(still - pause) <= 1.5, $"{expected}: la posa sta ferma {still} fotogrammi, attesi {pause:0.0}");
                Expect(kick > 0f == parameters.HitCameraDegrees > 0, $"{expected}: la camera si inclina di {Mathf.RadToDeg(kick)}°");
            }
            else
            {
                Expect(dummy.HitFlash.Hits == flashes && effects.Landed == landed && shards == 0 && still == 0 && kick == 0f, $"a vuoto: {dummy.HitFlash.Hits - flashes} lampi, {shards} schegge, {still} fotogrammi fermi, camera {kick}");
            }
        }

        Expect(seen.SequenceEqual(["attack_draw", "attack", "attack_2", "attack_3", "attack"]), $"i colpi in fila sono {string.Join(", ", seen)}");
        avatar.Free();
    }

    private void Expect(bool isRight, string failure)
    {
        if (!isRight)
        {
            _failures.Add($"colpi: {failure}");
        }
    }

    private static void Clear(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
