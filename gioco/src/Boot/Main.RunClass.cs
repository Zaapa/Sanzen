using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Boot;

/// <summary>
/// La classe della run scelta all'altare (SNZ-350, ND-08, ND-10, D-91, D-97): la schermata che si apre col portale della città, la richiesta a chi
/// decide (<see cref="MatchClasses.RequestRunClass"/>) e, col sì, la classe e l'equipaggiamento di base sul personaggio di questo PC; e, su chi decide,
/// la classe nel personaggio di un client. Nessuna regola qui: sono di <c>RunClassChoice</c> e di <see cref="ItemRules.GiveClassKit"/>.
/// </summary>
public partial class Main
{
    private const string RunClassTag = "[Sanzen] classe della run:";

    /// <summary>
    /// Chi decide: le regole della classe della run sui personaggi della partita. Nel dungeon, o con una run aperta, la classe non cambia; quella di un
    /// client si mette nel suo personaggio e si salva, e tutti lo vedono.
    /// </summary>
    private void DecideRunClasses(MatchSync match, MatchClasses classes, Simulation simulation)
    {
        classes.InDungeon = id => simulation.State.Runs.Of(id) is not null
            || (simulation.State.Progression.PlaceOf(id) is { } at && simulation.Content.Biomes.All.Any(biome => new DungeonFloors(biome).FloorOf(at.LocationId) is not null));
        classes.StoreRunClass = (id, characterClass) =>
        {
            if (Campaign is not { } campaign || campaign.Characters.All(character => character.CharacterId != id))
            {
                return SaveErrorCodes.SaveUnreadable;
            }

            var changed = campaign with
            {
                Characters = [.. campaign.Characters.Select(character => character.CharacterId == id ? character with { CharacterClass = characterClass } : character)],
            };
            var saved = CommitHosted(changed, true);
            if (!saved.IsSuccess)
            {
                return saved.Errors[0].Code;
            }

            match.AnnouncePresent();
            return null;
        };
    }

    /// <summary>
    /// La scelta della classe della run per il personaggio di questo PC: la schermata, che il portale apre prima di entrare, e l'equipaggiamento di
    /// base a chi entra nel dungeon senza un'arma adatta, anche portato dal gruppo.
    /// </summary>
    private void ShowRunClass(TestPlay testPlay, Guid characterId)
    {
        if (_match?.Classes is not { } classes || Simulation is not { } simulation)
        {
            return;
        }

        testPlay.DungeonEntered += () =>
        {
            if (_carried is { } carried && GiveRunKit(carried) > 0)
            {
                SaveCampaign();
            }
        };

        var screen = GameScenes.Instantiate<RunClassScreen>(RunClassScreen.Scene);
        var progression = simulation.State.Progression;
        screen.Setup(simulation.Content, () => progression.ProgressOf(characterId).Book, () => _carried?.CharacterClass.Id ?? default);
        screen.Confirmed += chosen =>
        {
            // Se ciò che la classe non porta non entra nello zaino non si chiede niente: la classe cambierebbe con un'arma che non può tenere.
            if (WhyNoRunKit(chosen) is { } code)
            {
                screen.ShowRefusal(code);
            }
            else
            {
                classes.RequestRunClass(chosen);
            }
        };
        Action<RunClassAnswer> answered = answer =>
        {
            if (answer.Code is null)
            {
                TakeRunClass(new ClassId(answer.Class));
            }

            if (IsInstanceValid(screen))
            {
                screen.ShowAnswer(answer);
            }
        };
        classes.RunClassAnswered += answered;
        screen.TreeExiting += () => classes.RunClassAnswered -= answered;
        testPlay.AddChild(screen);
        FollowAltarCall(testPlay, classes, screen, characterId);
        if (testPlay.Places is { } places)
        {
            places.ChooseRunClass = enter =>
            {
                if (!IsInstanceValid(screen) || screen.Visible)
                {
                    return IsInstanceValid(screen);
                }

                screen.Open(enter);
                return true;
            };
        }
    }

    /// <summary>
    /// La chiamata all'altare (SNZ-409): in gruppo, quando uno usa il portale, chi decide aspetta la classe di ognuno. Se il personaggio di questo PC è fra
    /// quelli aspettati la scelta si apre da sé (confermata, la classe basta: entra chi decide, per tutti); mentre la chiamata è aperta, in alto, «in
    /// attesa di…» coi nomi e i secondi che mancano. Chiusa la chiamata la scritta sparisce, e la scelta aperta da lei si chiude.
    /// </summary>
    private void FollowAltarCall(TestPlay testPlay, MatchClasses classes, RunClassScreen screen, Guid characterId)
    {
        var label = new Label
        {
            Name = AltarWaitName,
            Visible = false,
            ThemeTypeVariation = "SubheaderLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
        };
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        label.GrowHorizontal = Control.GrowDirection.Both;
        label.OffsetTop = 48;
        testPlay.AddChild(label);
        var called = false;
        Action<AltarCallUpdate> changed = update =>
        {
            if (!IsInstanceValid(label))
            {
                return;
            }

            if (!update.IsOpen)
            {
                label.Visible = false;
                if (called && IsInstanceValid(screen) && screen.Visible)
                {
                    screen.Close();
                }

                called = false;
                return;
            }

            var others = update.Waiting.Where(id => id != characterId)
                .Select(id => _match?.Present.FirstOrDefault(present => present.CharacterId == id)?.Name ?? "?").ToList();
            var seconds = update.SecondsLeft.ToString(System.Globalization.CultureInfo.InvariantCulture);
            label.Text = others.Count == 0
                ? TextTemplate.Fill(Tr("run_class.call_you"), new Dictionary<string, string> { ["seconds"] = seconds })
                : TextTemplate.Fill(Tr("run_class.call_waiting"), new Dictionary<string, string> { ["names"] = string.Join(", ", others), ["seconds"] = seconds });
            label.Visible = true;
            if (!called && update.Waiting.Contains(characterId))
            {
                called = true;
                if (IsInstanceValid(screen) && !screen.Visible)
                {
                    screen.Open(() => GD.Print($"{RunClassTag} scelta per la chiamata all'altare: entra chi decide, col gruppo"));
                }
            }
        };
        classes.AltarCallChanged += changed;
        label.TreeExiting += () => classes.AltarCallChanged -= changed;
    }

    /// <summary>
    /// Chi decide ha detto sì: il personaggio di questo PC gioca la prossima run con <paramref name="characterClass"/>, col combattente rifatto, i pezzi
    /// della classe dove valgono e l'equipaggiamento di base se non ha un'arma adatta; si salva (un client lo dice all'ospite) e tutti lo vedono.
    /// </summary>
    private void TakeRunClass(ClassId characterClass)
    {
        if (_carried is not { } carried || Simulation is not { } simulation || !simulation.Content.Classes.TryGet(characterClass, out var definition))
        {
            return;
        }

        var testPlay = World.GetChildCount() > 0 ? World.GetChild(0) as TestPlay : null;
        if (carried.CharacterClass.Id != characterClass)
        {
            carried.Reclass(definition);
            testPlay?.RebindCombat();
        }

        GiveRunKit(carried);
        if (testPlay is not null && Wardrobe is { } wardrobe)
        {
            wardrobe.WearInPlace(testPlay.Player.GetNode<ModularRig>("Body"), characterClass.Value);
        }

        var saved = SaveCampaign();
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{RunClassTag} classe {characterClass.Value} presa ma partita NON salvata: {saved.Errors[0]}");
        }

        GD.Print($"{RunClassTag} il personaggio di questo PC gioca da {characterClass.Value}, con {carried.Equipment.Weapon?.ItemId.Value ?? "nessuna arma"}");
        _match?.AnnouncePresent();
    }

    // L'equipaggiamento di base della classe a chi non ha un'arma adatta; quanti pezzi ha dato. Non mentre l'ospite decide qualcosa dello zaino.
    private int GiveRunKit(CarriedItems carried)
    {
        if (Simulation is not { } simulation || carried.HeldBecause is not null)
        {
            return 0;
        }

        var content = simulation.Content;
        var given = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid).GiveClassKit(carried.Inventory, carried.Equipment, carried.CharacterClass);
        if (!given.IsSuccess)
        {
            GD.PrintErr($"{RunClassTag} equipaggiamento di base di {carried.CharacterClass.Id.Value} non dato: {given.Errors[0]}");
            return 0;
        }

        if (given.Value > 0)
        {
            GD.Print($"{RunClassTag} {given.Value} pezzi di base di {carried.CharacterClass.Id.Value}: arma {carried.Equipment.Weapon?.ItemId.Value}");
        }

        return given.Value;
    }

    // Prima di chiedere la classe: l'equipaggiamento di base provato su una copia dello zaino. Il codice del no, o null se si può.
    private string? WhyNoRunKit(ClassId characterClass)
    {
        if (_carried is not { } carried || Simulation is not { } simulation || !simulation.Content.Classes.TryGet(characterClass, out var definition))
        {
            return null;
        }

        if (carried.HeldBecause is { } held)
        {
            return held;
        }

        var content = simulation.Content;
        var grid = content.Parameters.Inventory;
        var inventory = CharacterInventory.Read(grid.Width, grid.Height, id => content.Items.Get(id).Size, carried.Inventory.Placed);
        var equipment = new CharacterEquipment(carried.Equipment.Worn.Select(worn => (worn.Slot, (ItemPile?)worn.Pile)));
        if (inventory is null)
        {
            return null;
        }

        var tried = new ItemRules(content.Items, grid, Guid.NewGuid).GiveClassKit(inventory, equipment, definition);
        return tried.IsSuccess ? null : tried.Errors[0].Code;
    }
}
