using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-351 (ND-09), dalla scena principale coi dati veri, da soli (decide questo PC): la schermata dell'albero della classe è chiusa;
/// «albero» della console di prova la apre; le schede sono le classi sbloccate (le base, finché nessuna sottoclasse è sbloccata); per la classe
/// scelta c'è un riquadro per nodo, con l'aspetto del suo stato; un nodo bloccato dice il motivo, con il nome del nodo che serve prima, e
/// «Sblocca» è spento; scelto un nodo disponibile, «Sblocca» lo sblocca, i punti scendono e il riquadro cambia aspetto; Esc chiude. Nel dungeon
/// «albero» non la apre. Il posto <c>albero_classe</c> invita e apre la schermata, e in una stanza del dungeon non nasce.
/// <para>La configurazione della classe (SNZ-351, 19/12): sotto l'albero un riquadro per ogni posto di <c>combat.abilitySlots</c> e uno per ogni
/// abilità sbloccata; scelto l'ultimo posto e un'abilità, quella va lì (scambiandosi), il personaggio la usa da quel posto e l'HUD la mostra lì,
/// e la partita salvata la ricorda per la classe; «Svuota» la toglie. Tutto dai dati: nessun ID di classi, nodi o abilità.</para>
/// </summary>
public static class ClassTreeScreenCheck
{
    public const string SoloName = "albero";

    private const string Tag = "albero della classe";
    private const string CampaignName = "Prova SNZ-351";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene, false);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var characterClass = content.Classes.All.First(each => each.Parent is null && each.Tree.Any(node => node.Requires.Count > 0));
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene, true);
        try
        {
            Localization.SetLanguage("it", persist: false);
            main.ContinueCampaign(campaignId);
            await Frames(host, 2);
            if (main.ClassTree is not { } screen || main.World.GetChild(0) is not TestPlay { Play: { } play } testPlay)
            {
                failures.Add($"{Tag}: con «Continua» la scena non ha la schermata dell'albero o il personaggio");
                return failures;
            }

            if (screen.Visible)
            {
                failures.Add($"{Tag}: la schermata è aperta prima che la si apra");
            }

            // I punti della classe: quanto il primo nodo senza prerequisiti, così quello resta disponibile e gli altri bloccati.
            var progression = play.Simulation.State.Progression;
            var first = characterClass.Tree.First(node => node.Requires.Count == 0);
            progression.Track(play.CharacterId, progression.ProgressOf(play.CharacterId) with { Classes = ClassTrees.AddPoints(ClassBook.Empty, characterClass.Id, first.Cost) });

            var opened = testPlay.Commands.Submit(DebugCommandsName);
            await Frames(host, 3);
            if (opened is not { Done: true } || !screen.Visible)
            {
                failures.Add($"{Tag}: «albero» non apre la schermata ({opened?.Key})");
                return failures;
            }

            failures.AddRange(TheClassesAndTheTiles(screen, content, characterClass, progression.ProgressOf(play.CharacterId).Book));
            failures.AddRange(ALockedNodeSaysWhy(screen, characterClass));
            failures.AddRange(await UnlockingRefreshes(host, screen, characterClass, first, () => progression.ProgressOf(play.CharacterId).Book));
            failures.AddRange(await TheLoadout(host, screen, testPlay, content, characterClass, () => progression.ProgressOf(play.CharacterId).Book, store, campaignId));

            await Send(host, new InputEventAction { Action = "ui_cancel", Pressed = true });
            if (screen.UnlockButton.HasFocus())
            {
                await Send(host, new InputEventAction { Action = "ui_cancel", Pressed = true });
            }

            if (screen.Visible)
            {
                failures.Add($"{Tag}: Indietro non chiude la schermata");
            }

            failures.AddRange(await ThePlaceOfTheGuild(host, main, screen));

            // Nel dungeon «albero» non apre la schermata.
            var floor = content.Biomes.All.Select(biome => new Sanzen.Core.Rules.Dungeon.DungeonFloors(biome).PlaceOf(1)).First(place => place is not null)!;
            progression.MoveTo(play.CharacterId, new CharacterPlace(floor, System.Numerics.Vector3.Zero));
            var refused = testPlay.Commands.Submit(DebugCommandsName);
            if (refused is not { Done: false, Key: DebugCommands.ClassTreeDungeonKey } || screen.Visible)
            {
                failures.Add($"{Tag}: nel piano {floor} «albero» dice {refused?.Key} e la schermata {(screen.Visible ? "si apre" : "resta chiusa")}");
            }
        }
        finally
        {
            Stop(host, main);
        }

        return failures;
    }

    private const string DebugCommandsName = "albero";

    private static List<string> TheClassesAndTheTiles(ClassTreeScreen screen, Sanzen.Core.Data.Registries.ContentDb content, ClassDef characterClass, ClassBook book)
    {
        var failures = new List<string>();
        var unlocked = content.Classes.All.Where(each => each.Parent is null).Select(each => each.Id).ToList();
        if (!screen.Classes.SequenceEqual(unlocked) || screen.CurrentClass?.Id != characterClass.Id)
        {
            failures.Add($"{Tag}: le schede sono {string.Join(", ", screen.Classes.Select(each => each.Value))}, scelta {screen.CurrentClass?.Id.Value}; attese le classi base {string.Join(", ", unlocked.Select(each => each.Value))}");
        }

        var tiles = screen.NodeButtons.Select(tile => tile.Name.ToString()).Order(StringComparer.Ordinal).ToList();
        if (!tiles.SequenceEqual(characterClass.Tree.Select(node => node.Id.Value).Order(StringComparer.Ordinal)))
        {
            failures.Add($"{Tag}: i riquadri sono {string.Join(", ", tiles)}, non i nodi dell'albero");
        }

        var looks = new HashSet<string>();
        foreach (var node in characterClass.Tree)
        {
            var status = ClassTrees.StatusOf(book, characterClass, node.Id);
            var tile = screen.NodeButtonOf(node.Id);
            var expected = $"ClassNode{status.State}";
            looks.Add(expected);
            if (tile is null || tile.ThemeTypeVariation != expected || !tile.Text.Contains(Tr(ContentTextKeys.ClassNodeNameKey(characterClass.Id.Value, node.Id.Value)), StringComparison.Ordinal))
            {
                failures.Add($"{Tag}: il riquadro di {node.Id.Value} ha l'aspetto {tile?.ThemeTypeVariation} e il testo «{tile?.Text}», atteso {expected} col nome");
            }
        }

        if (!looks.SetEquals(["ClassNodeAvailable", "ClassNodeLocked"]))
        {
            failures.Add($"{Tag}: coi punti del primo nodo gli aspetti sono {string.Join(", ", looks)}");
        }

        if (screen.PointsLabel.Text.Length == 0 || !screen.PointsLabel.Text.Contains(book.Of(characterClass.Id).Points.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal))
        {
            failures.Add($"{Tag}: i punti non spesi dicono «{screen.PointsLabel.Text}»");
        }

        // SNZ-380: ogni nodo ha la sua icona e la classe il suo stemma.
        if (screen.NodeButtons.Any(tile => tile.Icon is null) || screen.Crest.Texture is null)
        {
            failures.Add($"{Tag}: senza icona {string.Join(", ", screen.NodeButtons.Where(tile => tile.Icon is null).Select(tile => tile.Name))}; stemma {(screen.Crest.Texture is null ? "assente" : "c'è")}");
        }

        if (screen.Links.GetChildCount() == 0)
        {
            failures.Add($"{Tag}: l'albero ha prerequisiti ma nessun tratto li lega");
        }

        return failures;
    }

    private static List<string> ALockedNodeSaysWhy(ClassTreeScreen screen, ClassDef characterClass)
    {
        var failures = new List<string>();
        var locked = characterClass.Tree.First(node => node.Requires.Count > 0);
        screen.Select(locked.Id);
        var needed = Tr(ContentTextKeys.ClassNodeNameKey(characterClass.Id.Value, locked.Requires[0].Value));
        if (!screen.ReasonLabel.Visible || !screen.ReasonLabel.Text.Contains(needed, StringComparison.Ordinal) || !screen.UnlockButton.Disabled)
        {
            failures.Add($"{Tag}: il nodo bloccato {locked.Id.Value} dice «{screen.ReasonLabel.Text}» (atteso il nome di {needed}), «Sblocca» {(screen.UnlockButton.Disabled ? "spento" : "acceso")}");
        }

        if (!screen.RequiresLabel.Text.Contains(needed, StringComparison.Ordinal))
        {
            failures.Add($"{Tag}: i prerequisiti di {locked.Id.Value} dicono «{screen.RequiresLabel.Text}»");
        }

        return failures;
    }

    private static async Task<List<string>> UnlockingRefreshes(Node host, ClassTreeScreen screen, ClassDef characterClass, Sanzen.Core.Data.Definitions.Trees.ClassNodeDef first, Func<ClassBook> book)
    {
        var failures = new List<string>();
        var tile = screen.NodeButtonOf(first.Id)!;
        tile.GrabFocus();
        await Frames(host, 1);
        tile.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 1);
        if (screen.Selected != first.Id || !screen.UnlockButton.HasFocus() || screen.UnlockButton.Disabled)
        {
            failures.Add($"{Tag}: scelto il nodo disponibile {first.Id.Value}, «Sblocca» non ha il focus o è spento");
        }

        // La conferma col controller: A su «Sblocca».
        await Send(host, new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true });
        await Frames(host, 3);
        if (!book().Of(characterClass.Id).Has(first.Id) || book().Of(characterClass.Id).Points != 0)
        {
            failures.Add($"{Tag}: confermato, {first.Id.Value} non è sbloccato o i punti non sono scesi ({book().Of(characterClass.Id).Points})");
        }

        if (screen.NodeButtonOf(first.Id)?.ThemeTypeVariation != "ClassNodeUnlocked" || !screen.MessageLabel.Visible || screen.UnlockButton.Visible)
        {
            failures.Add($"{Tag}: sbloccato, il riquadro di {first.Id.Value} ha l'aspetto {screen.NodeButtonOf(first.Id)?.ThemeTypeVariation}, l'esito «{screen.MessageLabel.Text}»");
        }

        return failures;
    }

    // Il posto della gilda (albero_classe): fuori dal dungeon invita e apre la schermata; in una stanza del dungeon non nasce.
    private static async Task<List<string>> ThePlaceOfTheGuild(Node host, Main main, ClassTreeScreen screen)
    {
        var failures = new List<string>();
        var marker = new LevelMarker(LevelMarkerKind.ClassTree, 1, 1, 1, null, 1, null, 0);
        var town = main.Levels!.All.First(level => level.Kind == LevelKind.Town);
        var room = main.Levels.All.First(level => level.Kind.IsDungeonRoom());
        var place = new Node3D();
        host.AddChild(place);
        try
        {
            var spots = main.Interactions!.Place(main.Levels.PlanOf(town) with { Markers = [marker] }, place);
            var inRoom = main.Interactions.Place(main.Levels.PlanOf(room) with { Markers = [marker] }, place);
            if (spots.Count != 1 || inRoom.Count != 0)
            {
                failures.Add($"{Tag}: il posto albero_classe nasce {spots.Count} volte in città e {inRoom.Count} in una stanza del dungeon");
                return failures;
            }

            if (spots[0].Invitation() != Tr("interaction.class_tree"))
            {
                failures.Add($"{Tag}: il posto della gilda invita con «{spots[0].Invitation()}»");
            }

            spots[0].Use();
            await Frames(host, 2);
            if (!screen.Visible)
            {
                failures.Add($"{Tag}: usato il posto della gilda, la schermata non si apre");
            }

            screen.Close();
        }
        finally
        {
            host.RemoveChild(place);
            place.Free();
        }

        return failures;
    }

    private static async Task<List<string>> TheLoadout(Node host, ClassTreeScreen screen, TestPlay testPlay, Sanzen.Core.Data.Registries.ContentDb content, ClassDef characterClass,
        Func<ClassBook> book, CampaignStore store, Guid campaignId)
    {
        var failures = new List<string>();
        var count = content.Parameters.Combat.AbilitySlots;
        var available = ClassLoadouts.Available(book(), characterClass);
        if (screen.SlotButtons.Count != count || !screen.AbilityButtons.Select(button => button.Name.ToString()).SequenceEqual(available.Select(ability => ability.Value)))
        {
            failures.Add($"{Tag}: la configurazione ha {screen.SlotButtons.Count} posti (attesi {count}) e le abilità {string.Join(", ", screen.AbilityButtons.Select(button => button.Name.ToString()))}");
            return failures;
        }

        if (available.Count == 0)
        {
            failures.Add($"{Tag}: la classe {characterClass.Id.Value} non ha abilità da mettere nei posti");
            return failures;
        }

        var last = count - 1;
        var ability = available[0];
        screen.SlotButtons[last].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 1);
        screen.AbilityButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 3);
        var combatant = testPlay.Player.Combat.Combatant;
        var icon = testPlay.Hud.AbilityIcons.ElementAtOrDefault(last);
        if (screen.ArmedSlot != last || ClassLoadouts.InSlot(book(), characterClass, last) != ability || combatant?.Abilities.InSlot(last) != ability || icon?.Ability != ability)
        {
            failures.Add($"{Tag}: scelti l'ultimo posto e {ability.Value}, il posto ha {ClassLoadouts.InSlot(book(), characterClass, last)?.Value}, il personaggio {combatant?.Abilities.InSlot(last)?.Value}, l'HUD {icon?.Ability?.Value}");
        }

        var saved = store.Load(campaignId);
        var slots = saved.IsSuccess ? saved.Value.Characters[0].Classes?.FirstOrDefault(standing => standing.Class == characterClass.Id)?.Slots : null;
        if (slots is null || slots.Count != count || slots[last] != ability)
        {
            failures.Add($"{Tag}: la partita salvata ha i posti [{string.Join(", ", slots?.Select(slot => slot?.Value ?? "-") ?? [])}] per {characterClass.Id.Value}");
        }

        screen.ClearButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 3);
        if (ClassLoadouts.InSlot(book(), characterClass, last) is not null || combatant?.Abilities.InSlot(last) is not null)
        {
            failures.Add($"{Tag}: «Svuota» lascia {ClassLoadouts.InSlot(book(), characterClass, last)?.Value} nell'ultimo posto");
        }

        return failures;
    }

    private static string Tr(string key) => TranslationServer.Translate(key).ToString();

    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        switch (released)
        {
            case InputEventJoypadButton button:
                button.Pressed = false;
                break;
            case InputEventAction action:
                action.Pressed = false;
                break;
        }

        Input.ParseInputEvent(released);
        await Frames(host, 1);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene, bool debugCommands)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = debugCommands;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }
}
