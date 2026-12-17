using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del KO (SNZ-203), dalla scena principale coi dati veri: un compagno in piedi, fatto solo nelle regole (in rete lo prova
/// <c>test-combattimento</c>), e un colpo mortale. Il personaggio va KO e non muore: è a terra, il segno dice il tempo e che nessuno qui lo
/// può rianimare (il compagno non è fra i presenti), non colpisce, non beve, ripone l'arma e non la estrae, e col comando del movimento
/// striscia, al passo della clip ko_crawl (SNZ-205). Il compagno, vicino, lo rianima: in piedi, con la vita del parametro. Di nuovo KO, finito il tempo muore come da
/// soli (SNZ-42): il corpo, e la rinascita che aspetta. Uscito il compagno, il colpo mortale uccide subito.
/// </summary>
public static class KnockoutCheck
{
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName DrawAction = "draw_weapon";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("KO: la prova non ha la cartella di prova");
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
            await KnockOut(host, main, failures);
        }
        finally
        {
            Input.ActionRelease(MoveUp);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task KnockOut(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"KO: {failure}");
            }
        }

        var simulation = main.Simulation!;
        var content = simulation.Content;
        var parameters = content.Parameters.Knockout;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterId = Guid.NewGuid();
        var characterClass = content.Classes.All[0];
        var weapon = content.Items.All.First(item => item.Kind == Sanzen.Core.Data.Definitions.ItemKind.Weapon && item.ClassTags.All(characterClass.Tags.Contains));
        var created = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-203", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 3f))).Value;
        var campaign = created with
        {
            Characters =
            [
                created.Characters[0] with
                {
                    Inventory = [new PlacedStack(0, 0, new ItemStack(Guid.NewGuid(), Potion, 2))],
                    Equipment = new CampaignEquipment(Weapon: new ItemStack(Guid.NewGuid(), weapon.Id, 1)),
                },
            ],
        };
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        // Un compagno in piedi accanto, solo nelle regole.
        var friend = PlayerCombatants.Create(Guid.NewGuid(), content.Classes.All[0], 1, EquipmentBonus.None, content.Parameters);
        simulation.State.Combat.Add(friend);
        var foe = new Combatant(Guid.NewGuid(), CombatTeam.Enemies, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<Sanzen.Core.Data.Definitions.StatId, double> { [Sanzen.Core.Data.Definitions.StatId.MaxHealth] = 1 }));
        play.PlayerCombat._UnhandledInput(new InputEventAction { Action = DrawAction, Pressed = true });
        await Seconds(host, 1);
        Expect(hero.CanGoDown, "con un compagno in piedi il personaggio non può andare KO");
        Expect(play.PlayerCombat.IsWeaponDrawn, "prima del KO l'arma non si estrae");

        // KO: a terra, non morto, il segno col tempo; non colpisce, non beve, ripone l'arma.
        Damage.Deal(foe, hero, hero.Health.Max * 10, simulation.Events.Publish);
        await Physics(host, 3);
        var rings = play.GetNode<MatchSync>("Match").Knockouts!.Rings!;
        Expect(hero.Health.IsDown && !hero.Health.IsDead && play.Player.IsDown && !play.Player.IsDead && play.Player.Animator.IsDown && Corpses(play).Count == 0,
            $"a vita zero, con un compagno, non va KO (KO {hero.Health.IsDown}, morto {hero.Health.IsDead}, {Corpses(play).Count} corpi)");
        Expect(rings.Own is { Icon: KnockoutIcon.Cross, Fill: > 0.9 } && rings.Caption.Visible
            && rings.Caption.Text.Contains(Math.Ceiling(parameters.Seconds).ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal),
            $"l'anello del KO non c'è o non dice il tempo ({rings.Own}: {rings.Caption.Text})");
        Expect(rings.Caption.Size.Y < 130f && rings.Caption.GetThemeFontSize("font_size") < 40, "niente scritte grandi: la riga del KO è piccola");
        Damage.Deal(foe, hero, 5, simulation.Events.Publish); // SNZ-210: un altro colpo a KO fatto, i nemici lasciano stare chi è a terra
        await Physics(host, 3);
        Expect(hero.Health.IsDown && !hero.Health.IsDead && Corpses(play).Count == 0, "un colpo di un nemico a KO fatto uccide chi è a terra");
        Expect(play.PlayerCombat.Attack() is not { IsSuccess: true } && !play.PlayerCombat.CanDrinkPotion && play.PlayerCombat.DrinkPotion() is not { IsSuccess: true },
            "da KO colpisce o beve");
        await Seconds(host, 1);
        var motion = play.Player.Animator.Motion!;
        Expect(!play.PlayerCombat.IsWeaponDrawn && !motion.IsWeaponInHand, "da KO l'arma resta in mano (entrerebbe nel pavimento)");
        play.PlayerCombat._UnhandledInput(new InputEventAction { Action = DrawAction, Pressed = true });
        await Physics(host, 10);
        Expect(!play.PlayerCombat.IsWeaponDrawn, "da KO estrae l'arma");
        Lying(play, "fermo", Expect);

        // Striscia: si muove, più piano del passo.
        var from = play.Player.GlobalPosition;
        const int Frames = 60;
        Input.ActionPress(MoveUp);
        await Physics(host, Frames);
        Input.ActionRelease(MoveUp);
        var crawled = (play.Player.GlobalPosition - from) with { Y = 0f };
        Lying(play, "striscia", Expect);
        var most = play.Player.Parameters!.MoveSpeed * parameters.CrawlShare * Frames / Engine.PhysicsTicksPerSecond;
        Expect(crawled.Length() > 0.05f && crawled.Length() <= (most * 1.25f) + 0.05f, $"da KO non striscia piano: {crawled.Length():0.00} m in un secondo, al più {most:0.00}");
        var pace = play.Player.Parameters!.MoveSpeed * parameters.CrawlShare;
        Expect(Math.Abs(pace - motion.CrawlSpeed) < 0.03f, $"striscia a {pace:0.00} m/s, la clip ko_crawl a {motion.CrawlSpeed:0.00}: le mani scivolano");

        // Il compagno vicino lo rianima.
        friend.MoveTo(hero.LocationId, hero.Position);
        Expect(simulation.State.Knockouts.Hold(friend, hero, parameters) is null, "il compagno vicino non può rianimare");
        await Seconds(host, parameters.RescueSeconds + 0.5);
        var health = (int)Math.Round(hero.Health.Max * parameters.RescueHealthShare, MidpointRounding.AwayFromZero);
        await Physics(host, 2);
        Expect(!hero.Health.IsDown && !hero.Health.IsDead && hero.Health.Current == health && !play.Player.IsDown && rings.Own is null && !rings.Caption.Visible,
            $"rianimato non si rialza con la vita del parametro ({hero.Health.Current}, attesa {health}; KO {hero.Health.IsDown})");

        // Di nuovo KO, e nessuno lo rianima: finito il tempo muore come da soli.
        Damage.Deal(foe, hero, hero.Health.Max * 10, simulation.Events.Publish);
        await Physics(host, 2);
        Expect(hero.Health.IsDown, "colpito di nuovo a morte non va KO");
        simulation.State.Knockouts.Step(parameters.Seconds - 0.5, simulation.State.Combat, parameters, simulation.Events.Publish);
        await Physics(host, 2);
        Expect(hero.Health.IsDown && Corpses(play).Count == 0, "muore prima della fine del tempo del KO");
        simulation.State.Knockouts.Step(1, simulation.State.Combat, parameters, simulation.Events.Publish);
        await Physics(host, 3);
        Expect(hero.Health.IsDead && play.Player.IsDead && !play.Player.IsDown && Corpses(play).Count == 1 && simulation.State.Deaths.IsWaiting(characterId),
            $"finito il tempo non muore come da soli (morto {hero.Health.IsDead}, {Corpses(play).Count} corpi, aspetta {simulation.State.Deaths.IsWaiting(characterId)})");

        // Rinato e senza compagni, il colpo mortale uccide subito.
        simulation.State.Combat.Remove(friend.Id);
        simulation.Tick(new SimTick(0, content.Parameters.Death.RespawnSeconds + 0.5));
        await Physics(host, 5);
        Expect(!hero.Health.IsDead && !hero.CanGoDown, $"rinato e da solo può ancora andare KO (morto {hero.Health.IsDead})");
        Damage.Deal(foe, hero, hero.Health.Max * 10, simulation.Events.Publish);
        await Physics(host, 2);
        Expect(hero.Health.IsDead && !hero.Health.IsDown, "da solo il colpo mortale non uccide subito");
    }

    // SNZ-211: a terra, in scena e dopo tutto ciò che muove le ossa, nessuna giuntura delle gambe e delle braccia sta alta sul suolo (la schiena, la parte più alta, è a 0,5 m; col PC di prova le quote sono dal piede del personaggio, 3-6 cm sopra il punto più basso del corpo).
    private static void Lying(TestPlay play, string when, Action<bool, string> expect)
    {
        var skeleton = play.Player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
        var ground = play.Player.GlobalPosition.Y;
        var parts = new System.Text.StringBuilder();
        foreach (var name in new[] { "pelvis", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r", "upper_arm_l", "forearm_l", "upper_arm_r", "forearm_r", "head" })
        {
            var at = (skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(name))).Origin;
            var height = at.Y - ground;
            parts.Append(System.Globalization.CultureInfo.InvariantCulture, $" {name} {height:0.00}");
            if (name.StartsWith("shin", StringComparison.Ordinal) || name.StartsWith("foot", StringComparison.Ordinal) || name.StartsWith("thigh", StringComparison.Ordinal))
            {
                expect(height is > -0.05f and < MostLegHeight, $"a terra ({when}) {name} è a {height:0.00} m dal suolo, al più {MostLegHeight:0.00}");
            }
        }

        GD.Print($"[test-game] KO {when}, quote da terra:{parts}; Body y mondo {play.Player.GetNode<Node3D>("Body").GlobalBasis.Y}");
    }

    private const float MostLegHeight = 0.4f;

    private static List<Corpse> Corpses(TestPlay play) => [.. play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<Corpse>()];

    private static async Task Seconds(Node host, double seconds)
    {
        var until = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (Time.GetTicksMsec() < until)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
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
