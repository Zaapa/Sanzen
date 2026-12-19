using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Targeting;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 delle frecce speciali (SNZ-301, docs/ABILITA_CLASSE.md §4-§6), dalla scena principale coi dati veri; da soli decide questo PC. Con la classe
/// che tira e ha frecce da incoccare nei posti: R incocca la prima, ripremuto la rimette nella faretra, F passa alla seconda e R torna alla prima. Il tiro
/// seguente è la freccia incoccata, con la sua stamina e la sua ricarica, e si vede (con la freccia di sempre finché manca il suo modello): il nemico di
/// prova brucia; poi l'arco è di nuovo normale (D3). La seconda lo congela e spegne il fuoco; il tiro dopo è una freccia normale. In ricarica non si
/// incocca; riponendo l'arco o finendo la stamina la freccia incoccata torna nella faretra. La classe e le frecce si scelgono dai registri.
/// </summary>
public static class NockCheck
{
    private const string Tag = "[test-game] frecce:";
    private const string AttackAction = "attack";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("frecce: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Nocks(host, main, failures);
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

    private static async Task Nocks(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"frecce: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var archer = content.Classes.All.FirstOrDefault(definition => definition.BasicAttack is { } attack && content.Abilities.Get(attack).Targeting.Projectile is not null
            && definition.Abilities.Count == 2 && definition.Abilities.All(ability => content.Abilities.Get(ability).Nocks));
        if (archer is null)
        {
            Expect(false, "i dati non hanno una classe che tira con due frecce da incoccare nei posti");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = UnlockedAbilities.Of(CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-301", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, archer.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value, content);
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 1);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { Stamina: { } pool } hero
            || play.Dummy?.Combatant is not { } dummy)
        {
            Expect(false, "con «Continua» la scena di prova non ha l'arciere con la stamina o il nemico di prova");
            return;
        }

        var (fire, frost, basic) = (archer.Abilities[0], archer.Abilities[1], archer.BasicAttack!.Value);
        var combat = play.PlayerCombat;
        play.Player.GlobalPosition = play.Dummy.GlobalPosition + new Vector3(0f, 0f, 8f);
        hero.Protect(1000);
        await Physics(host, 2);
        await Aim(host, play, play.Dummy);

        // 1. R incocca la prima, ripremuto la toglie; F passa alla seconda, R torna alla prima.
        var nocked = new List<AbilityId?>();
        foreach (var key in new[] { Key.R, Key.R, Key.F, Key.R })
        {
            Tap(key);
            await Physics(host, 1);
            nocked.Add(combat.Nocked);
        }

        Expect(nocked.SequenceEqual([fire, null, frost, fire]), $"R, R, F, R incoccano {string.Join(", ", nocked.Select(each => each?.Value ?? "niente"))}: attese {fire}, niente, {frost}, {fire}");

        // 2. Il tiro: la freccia incoccata, che si vede e brucia il nemico; costa la sua stamina e parte la sua ricarica; poi l'arco è normale.
        var fired = await Shoot(host, main, play, pool);
        var burning = await Until(host, () => dummy.Statuses.IsBurning, 120);
        GD.Print($"{Tag} fuoco: {fired.Ability}, stamina -{fired.Spent:0.#}, aspetti {fired.Looks}, brucia {burning} ({dummy.Statuses.BurnDamage} a colpo), incoccata dopo {combat.Nocked?.Value ?? "niente"}");
        Expect(fired.Ability == fire && fired.Looks == 1, $"il tiro con la freccia di fuoco incoccata è {fired.Ability} e se ne vedono {fired.Looks}");
        Expect(burning && dummy.Statuses.BurnDamage > 0, $"la freccia di fuoco non brucia il nemico (brucia {dummy.Statuses.IsBurning}, {dummy.Statuses.BurnDamage} a colpo)");
        Expect(combat.Nocked is null, $"dopo il tiro resta incoccata {combat.Nocked}");
        var fireDef = content.Abilities.Get(fire);
        Expect(hero.Abilities.RemainingCooldown(fire) > fireDef.CooldownSeconds - 3 && fired.Spent >= fireDef.StaminaCost - 1,
            $"la freccia di fuoco ricarica {hero.Abilities.RemainingCooldown(fire):0.#} s di {fireDef.CooldownSeconds} e spende {fired.Spent:0.#} di {fireDef.StaminaCost}");

        // 3. La freccia di ghiaccio congela e spegne il fuoco.
        Tap(Key.F);
        await Physics(host, 1);
        var frozen = await Shoot(host, main, play, pool);
        var froze = await Until(host, () => dummy.Statuses.IsFrozen, 120);
        GD.Print($"{Tag} ghiaccio: {frozen.Ability}, congelato {froze}, brucia {dummy.Statuses.IsBurning}");
        Expect(frozen.Ability == frost && froze && !dummy.Statuses.IsBurning, $"la freccia di ghiaccio ({frozen.Ability}) non congela il nemico ({froze}) o non spegne il fuoco ({dummy.Statuses.IsBurning})");

        // 4. Il tiro dopo è una freccia normale, e in ricarica R non incocca.
        var plain = await Shoot(host, main, play, pool);
        Tap(Key.R);
        await Physics(host, 1);
        Expect(plain.Ability == basic && plain.Spent < fireDef.StaminaCost - 1, $"il tiro dopo le frecce speciali è {plain.Ability} (stamina -{plain.Spent:0.#})");
        Expect(combat.Nocked is null, $"in ricarica R incocca {combat.Nocked}");

        // 5. Passata la ricarica: R incocca, e riponendo l'arco la freccia torna nella faretra; incoccata di nuovo, torna quando la stamina finisce.
        main.Simulation.Tick(new SimTick(0, 60));
        await Physics(host, 2);
        if (!combat.IsWeaponDrawn)
        {
            Tap(Key.X);
            await Physics(host, 1);
        }

        Tap(Key.R);
        await Physics(host, 1);
        var (before, drawn) = (combat.Nocked, combat.IsWeaponDrawn);
        Tap(Key.X);
        await Physics(host, 1);
        Expect(before == fire && drawn && !combat.IsWeaponDrawn && combat.Nocked is null,
            $"riponendo l'arco (incoccata {before}, in mano {drawn} -> {combat.IsWeaponDrawn}) resta incoccata {combat.Nocked}");
        Tap(Key.R);
        await Physics(host, 1);
        before = combat.Nocked;
        pool.Spend(pool.Current);
        await Physics(host, 2);
        Expect(before == fire && combat.Nocked is null, $"con la stamina finita (incoccata {before}) resta incoccata {combat.Nocked}");
    }

    /// <summary>Mira al nemico, tende la corda per un secondo e rilascia: l'abilità partita, la stamina spesa al rilascio e quante frecce nuove si vedono.</summary>
    private static async Task<(AbilityId? Ability, double Spent, int Looks)> Shoot(Node host, Main main, TestPlay play, StaminaPool pool)
    {
        var known = Shots(main).ToHashSet();
        await Aim(host, play, play.Dummy!);
        Input.ActionPress(AttackAction);
        await Physics(host, 60);
        var stamina = pool.Current;
        Input.ActionRelease(AttackAction);
        await Physics(host, 1);
        var spent = stamina - pool.Current;
        await Physics(host, 2);
        var fresh = Shots(main).Where(shot => !known.Contains(shot)).ToList();
        var shot = play.PlayerCombat.LastShot is { IsSuccess: true } used ? used.Value.AbilityId : (AbilityId?)null;
        return (shot, spent, fresh.Count(each => each.GetChildCount() > 0));
    }

    private static async Task Aim(Node host, TestPlay play, Node3D dummy)
    {
        var camera = play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        var center = dummy.GetNode<Hurtbox>("Hurtbox").Center;
        for (var pass = 0; pass < 3; pass++)
        {
            var offset = center - camera.GlobalPosition;
            camera.SetLook(0f, Mathf.Atan2(offset.Y, new Vector2(offset.X, offset.Z).Length()));
            await Physics(host, 4);
        }
    }

    private static void Tap(Key key)
    {
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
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

    private static async Task<bool> Until(Node host, Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        return condition();
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
