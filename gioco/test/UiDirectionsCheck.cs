using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.UI;
using Sanzen.UI.Directions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-194, dalla scena principale coi dati veri: senza i comandi di prova la prova delle direzioni non c'è; con,
/// il tasto <see cref="UiDirectionLooks.CycleKey"/> passa da quella di oggi ad A, B, C e di nuovo a quella di oggi, e ogni
/// direzione veste il menu principale, l'HUD (con la vita e la resistenza del personaggio), i segni dei compagni, il mirino e
/// l'inventario con la sezione finta di un corpo. Col controller il focus si muove nel menu e arriva fino al corpo
/// nell'inventario; a 1280×720, 1920×1080 e 2560×1440 niente esce dallo schermo; spenta, ogni schermata torna proprio
/// quella di prima (proprietà, temi, nodi). Con una cartella, salva le catture (<see cref="UiPicture"/>).
/// </summary>
public static class UiDirectionsCheck
{
    private const string CampaignName = "Prova SNZ-194";
    private static readonly Vector2I Capture = new(1920, 1080);
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1920, 1080), new(2560, 1440)];
    private static readonly string[] FileNames = ["oggi", "a-forgia", "b-runa", "c-blocco"];

    public static async Task<List<string>> Run(Node host, PackedScene mainScene, string? captures)
    {
        var failures = new List<string>();
        var window = host.GetWindow();
        var size = window.Size;
        if (captures is not null)
        {
            Directory.CreateDirectory(captures);
        }

        try
        {
            failures.AddRange(await NothingWithoutDebugCommands(host, mainScene));
            failures.AddRange(await Menu(host, mainScene, captures));
            failures.AddRange(await InGame(host, mainScene, captures));
        }
        finally
        {
            window.Size = size;
            await Frames(host, 2);
        }

        return failures;
    }

    private static async Task<List<string>> NothingWithoutDebugCommands(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, false);
        if (main.Looks is not null || main.HasNode(UiDirectionLooks.NodeName))
        {
            failures.Add("direzioni: senza i comandi di prova la prova delle direzioni c'è lo stesso");
        }

        var theme = main.Menu?.GetNode<Control>("Center").Theme;
        await Send(host, KeyPress(UiDirectionLooks.CycleKey));
        if (main.Menu?.GetNode<Control>("Center").Theme != theme)
        {
            failures.Add("direzioni: senza i comandi di prova il tasto T cambia il menu");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> Menu(Node host, PackedScene mainScene, string? captures)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene, true);
        Localization.SetLanguage("it", persist: false);
        await Resize(host, Capture);
        if (main.Looks is not { } looks || main.Menu is not { } menu)
        {
            failures.Add("direzioni: coi comandi di prova manca la prova delle direzioni o il menu");
            Stop(host, main);
            return failures;
        }

        var before = Dump(menu);
        await Shoot(host, main, captures, "menu", 0, null);
        for (var i = 0; i < UiDirectionLooks.Directions.Count; i++)
        {
            var direction = UiDirectionLooks.Directions[i];
            await Send(host, KeyPress(UiDirectionLooks.CycleKey));
            if (looks.Index != i || menu.GetNode<Control>("Center").Theme != direction.Theme)
            {
                failures.Add($"direzioni: dopo {i + 1} pressioni di T il menu non ha la direzione {direction.Letter} (indice {looks.Index})");
                continue;
            }

            if (menu.GetNodeOrNull("Center/Home/Title") is Label { ThemeTypeVariation: var variation } && variation != "TitleLabel")
            {
                failures.Add($"direzioni: nella direzione {direction.Letter} il titolo del menu non ha lo stile del titolo");
            }

            await Settle(host, direction);
            await Shoot(host, main, captures, "menu", i + 1, null);
            failures.AddRange(await ControllerMovesInTheMenu(host, menu, direction));
            failures.AddRange(await FitsAtEverySize(host, menu.GetNode("Center"), $"il menu della direzione {direction.Letter}"));
        }

        await Send(host, KeyPress(UiDirectionLooks.CycleKey));
        await Frames(host, 2);
        if (looks.Index != -1)
        {
            failures.Add($"direzioni: dopo la C, T non torna all'interfaccia di oggi (indice {looks.Index})");
        }

        failures.AddRange(Same(before, Dump(menu), "il menu"));
        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> ControllerMovesInTheMenu(Node host, MainMenu menu, UiDirection direction)
    {
        var failures = new List<string>();
        menu.NewGameButton.GrabFocus();
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.DpadDown, Pressed = true });
        var focus = menu.GetViewport().GuiGetFocusOwner();
        if (focus is not Button button || button == menu.NewGameButton || !menu.Home.IsAncestorOf(button))
        {
            failures.Add($"direzioni: nella direzione {direction.Letter} la croce in giù del controller non porta il focus alla voce dopo «Nuova partita» ({focus?.Name})");
        }

        await Settle(host, direction);
        return failures;
    }

    private static async Task<List<string>> InGame(Node host, PackedScene mainScene, string? captures)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene, true);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var characterClass = content.Classes.All.FirstOrDefault(definition => definition.Guard is not null) ?? content.Classes.All[0];
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene, true);
        Localization.SetLanguage("it", persist: false);
        await Resize(host, Capture);
        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Inventory is not { } inventory || main.World.GetChild(0) is not TestPlay play || main.Looks is not { } looks)
        {
            failures.Add("direzioni: con «Continua» la scena non ha l'inventario o la prova delle direzioni");
            Stop(host, main);
            return failures;
        }

        for (var i = 0; i < 600 && main.Loading.Covers; i++)
        {
            await Frames(host, 1);
        }

        await Frames(host, 4);
        var crosshair = play.Camera.Crosshair;
        var painter = play.Marks.GetNode<MarkPainter>("Painter");
        // Aperto e chiuso una volta già spenta, perché la sua misura è quella del contenuto vero.
        inventory.Toggle();
        await Frames(host, 3);
        inventory.Toggle();
        await Frames(host, 2);
        var before = (Dump(play.Hud), Dump(play.Marks), Dump(crosshair), Dump(inventory, false));
        var panel = inventory.Size;
        await ShootGame(host, main, play, inventory, captures, 0);
        for (var i = 0; i < UiDirectionLooks.Directions.Count; i++)
        {
            var direction = UiDirectionLooks.Directions[i];
            await Send(host, KeyPress(UiDirectionLooks.CycleKey));
            await Settle(host, direction);
            var view = play.Hud.GetChildren().OfType<DirectionHud>().FirstOrDefault();
            var combatant = play.Hud.Combatant;
            if (view is null || play.Hud.GetNode<Control>("Box").Visible || combatant is null)
            {
                failures.Add($"direzioni: nella direzione {direction.Letter} l'HUD non è quello della direzione");
            }
            else
            {
                var health = view.GetNode<ProgressBar>("%HealthBar");
                var stamina = view.GetNode<ProgressBar>("%StaminaBar");
                if (Math.Abs(health.Value - combatant.Health.Current) > 0.01 || Math.Abs(health.MaxValue - combatant.Health.Max) > 0.01)
                {
                    failures.Add($"direzioni: nella direzione {direction.Letter} la barra della vita dice {health.Value}/{health.MaxValue}, il personaggio {combatant.Health.Current}/{combatant.Health.Max}");
                }

                if (combatant.Guard is { } guard && Math.Abs(stamina.Value - guard.Stamina) > 0.01)
                {
                    failures.Add($"direzioni: nella direzione {direction.Letter} la resistenza dice {stamina.Value}, lo scudo {guard.Stamina}");
                }
            }

            if (crosshair.GetChildren().OfType<Control>().Count(child => child.Visible) != 1 || painter.Theme != direction.Theme)
            {
                failures.Add($"direzioni: nella direzione {direction.Letter} il mirino o i segni dei compagni non sono quelli della direzione");
            }

            failures.AddRange(await FitsAtEverySize(host, play.Hud, $"l'HUD della direzione {direction.Letter}"));
            await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.Back, Pressed = true });
            await Settle(host, direction);
            if (!inventory.Visible || inventory.GetNodeOrNull("Box/SampleCorpse") is null)
            {
                failures.Add($"direzioni: nella direzione {direction.Letter} il Back del controller non apre l'inventario con la sezione del corpo");
            }
            else
            {
                failures.AddRange(await ControllerReachesTheCorpse(host, inventory, direction));
                failures.AddRange(await FitsAtEverySize(host, inventory, $"l'inventario della direzione {direction.Letter}"));
            }

            await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.Back, Pressed = true });
            await Settle(host, direction);
            await ShootGame(host, main, play, inventory, captures, i + 1);
        }

        await Send(host, KeyPress(UiDirectionLooks.CycleKey));
        await Frames(host, 2);

        // Riaperto e richiuso, come lo vede chi gioca dopo aver spento la prova.
        inventory.Toggle();
        await Frames(host, 4);
        inventory.Toggle();
        await Frames(host, 2);
        failures.AddRange(Same(before.Item1, Dump(play.Hud), "l'HUD"));
        failures.AddRange(Same(before.Item2, Dump(play.Marks), "i segni dei compagni"));
        failures.AddRange(Same(before.Item3, Dump(crosshair), "il mirino"));
        failures.AddRange(Same(before.Item4, Dump(inventory, false), "l'inventario"));

        // Il pannello dell'inventario torna alla sua misura, o a quella minima del suo contenuto se è più grande: oggi, chiuso,
        // non si ricalcola e a volte apre un poco più stretto del contenuto.
        var wanted = panel.Max(inventory.GetCombinedMinimumSize());
        if (!inventory.Size.IsEqualApprox(wanted))
        {
            failures.Add($"direzioni: spenta la prova, il pannello dell'inventario è {inventory.Size} e non {wanted}");
        }
        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> ControllerReachesTheCorpse(Node host, InventoryScreen inventory, UiDirection direction)
    {
        var corpse = inventory.GetNode<Control>("Box/SampleCorpse");
        for (var i = 0; i < 20; i++)
        {
            if (inventory.GetViewport().GuiGetFocusOwner() is { } focus && corpse.IsAncestorOf(focus))
            {
                return [];
            }

            await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.DpadDown, Pressed = true });
        }

        return [$"direzioni: nella direzione {direction.Letter} la croce in giù del controller non arriva alla sezione del corpo ({inventory.GetViewport().GuiGetFocusOwner()?.GetPath()})"];
    }

    // Niente esce dallo schermo: ogni Control visibile sta dentro, alle tre misure.
    private static async Task<List<string>> FitsAtEverySize(Node host, Node root, string what)
    {
        var failures = new List<string>();
        foreach (var size in Sizes)
        {
            await Resize(host, size);
            var view = new Rect2(Vector2.Zero, size);
            var outside = new List<string>();
            Outside(root, view, outside);
            if (outside.Count > 0)
            {
                failures.Add($"direzioni: a {size.X}×{size.Y} {what} esce dallo schermo: {string.Join(", ", outside.Take(5))}");
            }
        }

        await Resize(host, Capture);
        return failures;
    }

    private static void Outside(Node node, Rect2 view, List<string> outside)
    {
        if (node is CanvasItem { Visible: false })
        {
            return;
        }

        if (node is Control { Size: { X: > 0f, Y: > 0f } } control && !view.Grow(1f).Encloses(control.GetGlobalRect()))
        {
            outside.Add($"{control.Name} {control.GetGlobalRect()}");
        }

        for (var i = 0; i < node.GetChildCount(); i++)
        {
            Outside(node.GetChild(i), view, outside);
        }
    }

    private static async Task Shoot(Node host, Main main, string? folder, string screen, int index, Action? before)
    {
        if (folder is null)
        {
            return;
        }

        await Frames(host, 2);
        before?.Invoke();
        var picture = new UiPicture(Capture);
        picture.Backdrop(new Color(0.42f, 0.5f, 0.56f), new Color(0.3f, 0.32f, 0.26f));
        picture.Paint(main);
        var path = Path.Combine(folder, $"{FileNames[index]}-{screen}.png");
        var error = picture.ToImage().SavePng(path);
        GD.Print($"[test-interfaccia] cattura {path}: {error}");
    }

    private static async Task ShootGame(Node host, Main main, TestPlay play, InventoryScreen inventory, string? folder, int index)
    {
        if (folder is null)
        {
            return;
        }

        var crosshair = play.Camera.Crosshair;
        var painter = play.Marks.GetNode<MarkPainter>("Painter");
        var (shown, marks) = (crosshair.Visible, painter.Marks);
        main.Looks?.Toast.Clear();
        var fake = new List<ShownMark>
        {
            new(MarkKind.CompanionInView, new ScreenBox(1180f, 400f, 180f, 40f)) { Text = "Ettore", Health = 0.65f },
            new(MarkKind.CompanionAway, new ScreenBox(1770f, 470f, 140f, 50f)) { Text = "Brunilde · 42 m", Direction = new System.Numerics.Vector2(1f, 0f), Health = -1f },
        };
        await Shoot(host, main, folder, "hud", index, () =>
        {
            crosshair.Visible = true;
            painter.Marks = fake;
        });
        crosshair.Visible = shown;
        painter.Marks = marks;
        inventory.Toggle();
        await Settle(host, UiDirectionLooks.Directions[Math.Max(0, index - 1)]);
        await Shoot(host, main, folder, "inventario", index, null);
        inventory.Toggle();
        await Frames(host, 2);
    }

    // Il testo di ciò che una direzione può cambiare: spenta, deve tornare uguale.
    private static string Dump(Node root, bool rootSize = true)
    {
        var text = new StringBuilder();
        Dump(root, root, text, rootSize);

        // I nodi fatti dal codice hanno un nome con un numero che cambia: conta solo che ci siano.
        return System.Text.RegularExpressions.Regex.Replace(text.ToString(), "@([A-Za-z]+)@[0-9]+", "@$1@");
    }

    private static void Dump(Node root, Node node, StringBuilder text, bool rootSize)
    {
        text.Append(root.GetPathTo(node)).Append(' ').Append(node.GetClass());
        if (node is CanvasItem item)
        {
            text.Append(" visible=").Append(item.Visible).Append(" modulate=").Append(item.Modulate);
        }

        if (node is Control control)
        {
            text.Append(" theme=").Append(control.Theme?.ResourcePath ?? "-").Append(" variation=").Append(control.ThemeTypeVariation)
                .Append(" rect=").Append(control.Position).Append((node != root || rootSize) && (control.IsVisibleInTree() || control.GetParent() is not Container) ? control.Size : Vector2.Zero).Append(" scale=").Append(control.Scale)
                .Append(" anchors=").Append(control.AnchorLeft).Append(',').Append(control.AnchorTop).Append(',').Append(control.AnchorRight).Append(',').Append(control.AnchorBottom);
            foreach (var entry in control.GetPropertyList())
            {
                var name = entry["name"].AsString();
                if (name.StartsWith("theme_override_", StringComparison.Ordinal) && control.Get(name).VariantType != Variant.Type.Nil)
                {
                    text.Append(' ').Append(name).Append('=').Append(control.Get(name));
                }
            }
        }

        if (node is MarkPainter painter)
        {
            text.Append(" marks=").Append(painter.Light).Append(painter.Dark).Append(painter.Danger).Append(painter.Warning).Append(painter.FontSize).Append(painter.OutlineSize);
        }

        text.Append('\n');
        for (var i = 0; i < node.GetChildCount(); i++)
        {
            Dump(root, node.GetChild(i), text, rootSize);
        }
    }

    private static List<string> Same(string before, string after, string what)
    {
        if (before == after)
        {
            return [];
        }

        var (a, b) = (before.Split('\n'), after.Split('\n'));
        var first = Enumerable.Range(0, Math.Max(a.Length, b.Length)).First(i => i >= a.Length || i >= b.Length || a[i] != b[i]);
        return [$"direzioni: spenta la prova, {what} non è quello di prima: «{(first < a.Length ? a[first] : "-")}» ora è «{(first < b.Length ? b[first] : "-")}»"];
    }

    private static async Task Settle(Node host, UiDirection direction)
    {
        var seconds = Math.Max(direction.EnterSeconds, direction.FocusSeconds) + 0.15f;
        await host.ToSignal(host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        await Frames(host, 1);
    }

    private static async Task Resize(Node host, Vector2I size)
    {
        host.GetWindow().Size = size;
        await Frames(host, 2);
        host.GetWindow().Size = size;
        await Frames(host, 2);
    }

    private static InputEventKey KeyPress(Key key) => new() { PhysicalKeycode = key, Pressed = true };

    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        switch (released)
        {
            case InputEventKey key:
                key.Pressed = false;
                break;
            case InputEventJoypadButton button:
                button.Pressed = false;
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
