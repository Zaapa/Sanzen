using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dell'HUD fuori dal dungeon (SNZ-384), nella corsa di test-interfaccia, dalla scena principale coi dati veri, da soli: al campo base e in
/// città, dove non si ha una classe in mano, l'HUD non mostra le icone delle abilità né il rombo dei posti rapidi, e i loro tasti non fanno niente
/// (ferito e con una pozione nel rombo, il posto non si può usare e la pozione resta); dal portale dell'altare, nel piano 1 del dungeon, le icone e il
/// rombo tornano e il posto della pozione si può usare.
/// </summary>
public static class ClassKitHudCheck
{
    private const string Tag = "abilità fuori dal dungeon";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            return [$"{Tag}: la prova non ha la cartella di prova"];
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
            await OutsideAndInside(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task OutsideAndInside(Node host, Main main, List<string> failures)
    {
        void Expect(bool ok, string what)
        {
            if (!ok)
            {
                failures.Add($"{Tag}: {what}");
            }
        }

        if (main.Simulation is not { } simulation)
        {
            Expect(false, "la simulazione non si compone coi dati del gioco");
            return;
        }

        var content = simulation.Content;
        var created = CreateCampaign(main, content);
        if (!created.IsSuccess)
        {
            Expect(false, $"la partita di prova non si crea ({created.Errors[0]})");
            return;
        }

        var character = created.Value.Characters.Single();
        main.EnterCampaign(created.Value, character.CharacterId);
        await Frames(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.Places is not { } places || play.PlayerCombat.Combatant is not { } hero
            || play.PlayerCombat.Quick is not { } quick || main.Inventory?.Carried is not { } carried
            || play.GetNodeOrNull<LevelTrial>("LevelTrial") is not { Floors.Floors: { } floors } trial
            || content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Potion && item.Heal > 0) is not { } potion)
        {
            Expect(false, "entrando in partita la scena non ha il personaggio che combatte, il rombo, l'inventario, i piani del dungeon o una pozione che cura");
            return;
        }

        // Una pozione nel rombo, e il personaggio ferito: nel dungeon il posto si userebbe.
        var inventory = carried.Inventory;
        var free = Enumerable.Range(0, inventory.Slots.Count).First(slot => inventory.Slots[slot] is null && inventory.Fits(slot, potion.Id));
        inventory.Set(free, new ItemPile(Guid.NewGuid(), potion.Id, 3));
        quick.Assign(QuickSlot.Up, potion.Id);
        var hud = play.Hud;
        var combat = play.PlayerCombat;
        int Potions() => inventory.Slots.Where(pile => pile?.ItemId == potion.Id).Sum(pile => pile!.Quantity);

        async Task Outside(string where)
        {
            hero.Health.Lose(Math.Max(0, hero.Health.Current - 1));
            await Frames(host, 3);
            var before = (Uses: combat.AbilityUses, Potions: Potions(), Health: hero.Health.Current);
            Expect(hero.Abilities.InSlot(0) is not null, $"{where}: il personaggio non ha un'abilità nel primo posto, la prova non direbbe niente");
            Expect(!hud.Abilities.Visible, $"{where} l'HUD mostra le icone delle abilità");
            Expect(!hud.Rombo.Visible, $"{where} l'HUD mostra il rombo dei posti rapidi");
            Expect(!combat.CanUseQuick(QuickSlot.Up), $"{where} il posto della pozione si può usare");

            // I tasti: l'abilità del primo posto e il posto in alto del rombo.
            Press(PlayerCombat.AbilityActions[0]);
            Press(PlayerCombat.QuickActions[(int)QuickSlot.Up]);
            await Frames(host, 3);
            var useAbility = combat.UseAbility(0);
            var useQuick = combat.UseQuick(QuickSlot.Up);
            await Frames(host, 2);
            Expect(useAbility is null && useQuick is null && combat.AbilityUses == before.Uses && Potions() == before.Potions && hero.Health.Current == before.Health,
                $"{where} i tasti fanno qualcosa: abilità {useAbility?.IsSuccess.ToString() ?? "niente"} (usate {before.Uses} → {combat.AbilityUses}), rombo {useQuick?.IsSuccess.ToString() ?? "niente"}, pozioni {before.Potions} → {Potions()}, vita {before.Health} → {hero.Health.Current}");
            GD.Print($"[test-interfaccia] {Tag}: {where} abilità {hud.Abilities.Visible}, rombo {hud.Rombo.Visible}, abilità usate {combat.AbilityUses}, pozioni {Potions()}");
        }

        // Al campo base, dove comincia la partita.
        var atCamp = await Until(host, () => places.Current?.Level.Kind == LevelKind.BaseCamp && places.Level is { Visible: true }, 900);
        Expect(atCamp, $"la partita nuova non comincia al campo base: in {places.Current?.Name}");
        await Outside("al campo base");

        // In città, davanti al portale dell'altare.
        var town = trial.Floors!.Biome!.ExitTo!;
        var altar = places.Map.AltarOf(town)!.Value;
        var altarPoint = places.Map.PointOf(altar.Place, altar.At);
        play.Player.PutBack(new Vector3(altarPoint.X, altarPoint.Y, altarPoint.Z));
        var inTown = await Until(host, () => places.Current?.Name == town && places.Level is { Visible: true }, 900);
        Expect(inTown, $"il personaggio non arriva in {town}: in {places.Current?.Name}");
        await Outside($"in {town}");

        // Dal portale al piano 1: le icone e il rombo tornano.
        var portal = places.Invite?.Spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.Portal);
        if (portal is null)
        {
            Expect(false, $"in {town} davanti all'altare non c'è il portale");
            return;
        }

        // Le pozioni di prima, se fuori se ne fosse bevuta qualcuna: il piano 1 prova solo che il posto torna.
        inventory.Set(free, new ItemPile(Guid.NewGuid(), potion.Id, 3));
        portal.Use();
        await RunClassCheck.EnterWithTheProposedClass(host, main); // SNZ-350: la scelta della classe della run, con quella proposta
        var first = floors.PlaceOf(1);
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == first && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 900);
        hero.Health.Lose(Math.Max(0, hero.Health.Current - 1));
        await Frames(host, 5);
        Expect(arrived, $"dal portale il personaggio non arriva nel piano {first}");
        // L'HUD si riscrive nei fotogrammi del disegno, che dopo un piano costruito senza finestra arrivano più radi di quelli della fisica (SNZ-350).
        await Until(host, () => hud.Abilities.Visible && hud.Rombo.Visible, 120);
        Expect(hud.Abilities.Visible && hud.AbilityIcons[0].Frame.Visible, "nel piano 1 l'HUD non mostra le icone delle abilità");
        Expect(hud.Rombo.Visible && hud.QuickSlots[(int)QuickSlot.Up].Icon is not null, "nel piano 1 l'HUD non mostra il rombo con la pozione");
        Expect(combat.CanUseQuick(QuickSlot.Up), "nel piano 1, ferito, il posto della pozione non si può usare");
        GD.Print($"[test-interfaccia] {Tag}: nel piano {first} abilità {hud.Abilities.Visible}, rombo {hud.Rombo.Visible}, pozione usabile {combat.CanUseQuick(QuickSlot.Up)}");
    }

    // Un tasto premuto e lasciato, come dalla tastiera.
    private static void Press(StringName action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
    }

    private static Result<Campaign> CreateCampaign(Main main, ContentDb content)
    {
        var choices = CharacterChoices.From(content);
        var member = new CampaignMember(main.Session.MemberId, "Prova");
        var character = new NewCharacter(
            Guid.NewGuid(),
            member,
            "Prova",
            new RaceId(choices.Races[0].Id),
            new ClassId(choices.Classes[0].Id),
            new JobId(choices.Jobs[0].Id),
            new CharacterLocation("test_play", 0f, 0f, 0f));
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        return NewGame.Create(store, content, Guid.NewGuid(), "Prova SNZ-384", character, GameVersion.Current, DateTimeOffset.Now);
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
