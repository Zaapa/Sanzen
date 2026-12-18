using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common.Commands;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della console dei comandi di prova (SNZ-213), dalla scena principale coi dati veri: senza i comandi di prova la console non
/// c'è; con, il tasto sotto Esc (e <c>\</c>) la apre, il personaggio sta fermo mentre è aperta, Esc la chiude. «vai» porta il personaggio
/// in un luogo di una sottocartella di <c>gioco/livelli</c>, scelto fra i nomi letti all'avvio (nessun nome scritto qui), e Tab lo completa;
/// «dai» mette gli oggetti nell'inventario; «ora» sposta l'orologio; un luogo che non c'è ha il suo errore a schermo; freccia su richiama.
/// </summary>
public static class DebugConsoleCheck
{
    private const string Tag = "console";
    private static readonly StringName MoveUp = "move_up";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        await WithoutDebugCommands(host, testPlayScene, failures);

        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"{Tag}: la prova non ha la cartella di prova");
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
            await WithDebugCommands(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    // Il gioco esportato senza --debug-commands: niente console, e chi esegue i comandi dice di no.
    private static async Task WithoutDebugCommands(Node host, PackedScene testPlayScene, List<string> failures)
    {
        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = false;
        host.AddChild(play);
        await Frames(host, 2);
        if (play.CommandConsole is not null)
        {
            failures.Add($"{Tag}: senza i comandi di prova la console c'è");
        }

        if (play.Commands.Submit("aiuto") is not { Done: false, Key: DebugCommands.RefusedKey })
        {
            failures.Add($"{Tag}: senza i comandi di prova un comando non è rifiutato");
        }

        host.RemoveChild(play);
        play.Free();
    }

    private static async Task WithDebugCommands(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"{Tag}: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-213", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 4);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.Play?.Carried is not { } carried || play.CommandConsole is not { } console)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio o la console");
            return;
        }

        // Il tasto apre, il personaggio sta fermo, Esc chiude; anche «\» apre.
        Expect(!console.IsOpen, "la console è aperta prima del tasto");
        Push(host, new InputEventKey { PhysicalKeycode = Key.Quoteleft, Keycode = Key.Backslash, Pressed = true });
        await Frames(host, 2);
        Expect(console.IsOpen && console.Field.HasFocus(), $"il tasto sotto Esc non apre la console col cursore nella riga (aperta {console.IsOpen})");
        var still = play.Player.GlobalPosition;
        Input.ActionPress(MoveUp);
        await Physics(host, 30);
        Input.ActionRelease(MoveUp);
        Expect(play.Player.GlobalPosition.DistanceTo(still) < 0.05f, $"con la console aperta il personaggio si muove: da {still} a {play.Player.GlobalPosition}");
        Push(host, new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = true });
        await Frames(host, 2);
        Expect(!console.IsOpen, "Esc non chiude la console");
        Push(host, new InputEventKey { PhysicalKeycode = Key.Backslash, Keycode = Key.Backslash, Pressed = true });
        await Frames(host, 2);
        Expect(console.IsOpen, "«\\» non apre la console");

        // «vai»: un luogo di una sottocartella, scelto fra quelli letti all'avvio, e Tab ne completa il nome.
        var levels = play.Levels!.All;
        var place = levels.Where(level => level.File.Contains('/', StringComparison.Ordinal)).OrderBy(level => level.Name, StringComparer.Ordinal).FirstOrDefault();
        if (place is null)
        {
            Expect(false, "nessun .livello in una sottocartella di gioco/livelli");
            return;
        }

        Expect(play.Commands.Names(CommandArgumentKind.Place).Count == levels.Count, $"i luoghi della console sono {play.Commands.Names(CommandArgumentKind.Place).Count}, i .livello {levels.Count}");
        var typed = "vai " + place.Name[..Math.Min(3, place.Name.Length)];
        console.Field.Text = typed;
        Push(host, new InputEventKey { PhysicalKeycode = Key.Tab, Keycode = Key.Tab, Pressed = true });
        await Frames(host, 1);
        var completed = console.Field.Text;
        Expect(completed.StartsWith(typed, StringComparison.Ordinal) && ("vai " + place.Name + " ").StartsWith(completed, StringComparison.Ordinal) || completed == "vai " + place.Name + " ",
            $"Tab completa «{typed}» in «{completed}», non verso {place.Name}");

        console.Enter("vai " + place.Name);
        var trial = play.GetNode<LevelTrial>("LevelTrial");
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == place.Name && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 300);
        Expect(arrived, $"«vai {place.Name}» non porta il personaggio nel luogo ({place.File}): è in {play.Player.GlobalPosition}, il luogo aperto è {trial.Level?.Plan.Level.Name}");
        Expect(console.Lines.LastOrDefault() == Filled(DebugCommands.GoKey, ("place", place.Name)), $"dopo «vai» la console dice «{console.Lines.LastOrDefault()}»");

        // «dai»: gli oggetti entrano nell'inventario.
        var item = content.Items.All.First(definition => definition.MaxStack >= 3);
        int Held() => carried.Inventory.Slots.Where(pile => pile?.ItemId == item.Id).Sum(pile => pile!.Quantity);
        var before = Held();
        console.Enter($"dai {item.Id.Value} 3");
        await Frames(host, 2);
        Expect(Held() == before + 3, $"«dai {item.Id.Value} 3»: nell'inventario ce ne sono {Held()}, prima {before}");
        Expect(console.Lines.LastOrDefault() == Filled(DebugCommands.GiveKey, ("count", "3"), ("item", item.Id.Value)), $"dopo «dai» la console dice «{console.Lines.LastOrDefault()}»");

        // SNZ-272: «dai» col grado, dopo quanti: la pila nuova è di quel grado; un grado che non c'è ha il suo errore.
        var weapon = content.Items.All.First(definition => definition.Kind == Sanzen.Core.Data.Definitions.ItemKind.Weapon);
        console.Enter($"dai {weapon.Id.Value} 1 fine");
        await Frames(host, 2);
        var fine = carried.Inventory.Slots.Count(pile => pile?.ItemId == weapon.Id && pile.Grade == Sanzen.Core.Data.Definitions.ItemGrade.Fine);
        Expect(fine == 1, $"«dai {weapon.Id.Value} 1 fine»: nell'inventario ci sono {fine} pile Fine di {weapon.Id.Value}; la console dice «{console.Lines.LastOrDefault()}»");
        console.Enter($"dai {weapon.Id.Value} 1 leggendario");
        await Frames(host, 1);
        Expect(console.Lines.LastOrDefault() == "Grado sconosciuto: leggendario (common, good, fine, masterwork)", $"«dai … leggendario» dice «{console.Lines.LastOrDefault()}»");

        // «ora»: l'orologio della partita.
        console.Enter("ora 22:30");
        await Frames(host, 1);
        var now = play.Play.Simulation.State.Calendar.Now;
        Expect(now is { Hour: 22, Minute: 30 or 31 }, $"«ora 22:30»: l'orologio dice {now}");

        // Un luogo che non c'è: l'errore a schermo, nella lingua del gioco.
        console.Enter("vai nessun_luogo");
        await Frames(host, 1);
        Expect(console.Lines.LastOrDefault() == "Luogo sconosciuto: nessun_luogo", $"«vai nessun_luogo» dice «{console.Lines.LastOrDefault()}»");

        // Freccia su: il comando di prima.
        Push(host, new InputEventKey { PhysicalKeycode = Key.Up, Keycode = Key.Up, Pressed = true });
        await Frames(host, 1);
        Expect(console.Field.Text == "vai nessun_luogo", $"freccia su richiama «{console.Field.Text}»");

        await Floors(host, main, play, console, trial, Expect);
        console.Close();
    }

    // SNZ-170: «piano 1» porta all'ingresso del primo piano del dungeon, fatto dalle stanze vere, coi nemici ai loro punti; dalla discesa si
    // arriva all'ingresso del piano 2, sotto la schermata «Piano 2»; un piano che il dungeon non ha è un errore.
    private static async Task Floors(Node host, Main main, TestPlay play, DebugConsole console, LevelTrial trial, Action<bool, string> expect)
    {
        var floors = trial.Floors?.Floors;
        if (floors is null)
        {
            expect(false, "i piani del dungeon non ci sono");
            return;
        }

        var enemiesBefore = play.Enemies.Enemies.Count;
        console.Enter("piano 1");
        var first = floors.PlaceOf(1);
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == first && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 300);
        expect(arrived, $"«piano 1» non porta il personaggio in {first}: il luogo aperto è {trial.Level?.Plan.Level.Name}");
        expect(console.Lines.LastOrDefault() == Filled(DebugCommands.FloorKey, ("floor", "1")), $"dopo «piano 1» la console dice «{console.Lines.LastOrDefault()}»");
        var expected = trial.Level?.Plan.Markers.Count(marker => marker.Kind == Sanzen.Core.Levels.LevelMarkerKind.Enemy) ?? 0;
        var spawned = await Until(host, () => play.Enemies.Enemies.Count >= enemiesBefore + expected, 120);
        expect(expected > 0 && spawned, $"al piano 1 i nemici sono {play.Enemies.Enemies.Count - enemiesBefore}, i punti nemico pieni {expected}");

        var descent = trial.Shown?.GetNodeOrNull<Sanzen.Gameplay.Interactions.InteractionInvite>(nameof(Sanzen.Gameplay.Interactions.InteractionInvite))?.Spots
            .FirstOrDefault(spot => spot.Marker?.Kind == Sanzen.Core.Levels.LevelMarkerKind.Portal);
        if (descent is null)
        {
            expect(false, "il piano 1 non ha la discesa");
            return;
        }

        expect(descent.Invitation() == Filled(LevelTrial.DescendKey, ("floor", "2")), $"l'invito della discesa dice «{descent.Invitation()}»");
        descent.Use();
        var second = floors.PlaceOf(2);
        arrived = await Until(host, () => trial.Level?.Plan.Level.Name == second && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 300);
        expect(arrived, $"dalla discesa non si arriva in {second}: il luogo aperto è {trial.Level?.Plan.Level.Name}");
        var title = main.Loading.GetNode<Label>("Place").Text;
        expect(title == "Piano 2", $"la schermata del piano dice «{title}»");
        expect(trial.Level?.Plan.Start is { } start && trial.Arrival is { } arrival && arrival.DistanceTo(trial.Shown!.Position + new Vector3(start.X, start.Y, start.Z)) < 1f, "al piano 2 non si arriva all'ingresso");

        console.Enter("piano 99");
        await Frames(host, 1);
        expect(console.Lines.LastOrDefault() != Filled(DebugCommands.FloorKey, ("floor", "99")), "«piano 99» va in un piano che il dungeon non ha");

        // Tre piani di fila, in meno dei secondi in cui il luogo di prima resta: mai due luoghi sullo stesso angolo.
        foreach (var number in new[] { 1, 2, 3 })
        {
            console.Enter($"piano {number}");
            var name = floors.PlaceOf(number);
            arrived = await Until(host, () => trial.Level?.Plan.Level.Name == name && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 300);
            var places = play.GetChildren().OfType<Node3D>().Where(node => node.Name.ToString().StartsWith("TrialPlace", StringComparison.Ordinal) && !node.IsQueuedForDeletion()).ToList();
            var shared = places.GroupBy(node => Mathf.RoundToInt(node.Position.X)).Where(corner => corner.Count() > 1).Select(corner => corner.Key).ToList();
            expect(arrived && shared.Count == 0, $"«piano {number}» di fila: arrivato {arrived}, luoghi sullo stesso angolo in {string.Join(", ", shared)} ({string.Join(", ", places.Select(node => $"{node.Name} {node.Position.X}"))})");
        }
    }

    private static string Filled(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(TranslationServer.Translate(key).ToString(), values.ToDictionary(value => value.Name, value => value.Value));

    private static void Push(Node host, InputEventKey key)
    {
        host.GetViewport().PushInput(key);
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key.PhysicalKeycode, Keycode = key.Keycode, Pressed = false });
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
