using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-75: il tema «Forgia» è il tema di tutto il gioco. Il progetto lo usa (in un .tres di testo), lo schermo di
/// base è 1920×1080 con canvas_items ed expand, i quattro caratteri hanno la loro OFL, le scene di scenes/ui e scenes/boot non
/// ritoccano colori né misure dei caratteri, e il tema veste anche OptionButton, CheckBox, schede e campi di testo coi cinque
/// stati e il focus color brace. Poi, dalla scena principale coi dati veri, ogni schermata di oggi (menu e sotto-schermate,
/// opzioni, ospita e unisciti, continua, menu in partita, HUD coi segni e l'invito, inventario, fucina (SNZ-216), bacheca e bancone della gilda
/// col diario dell'HUD (SNZ-368), caricamento, errori dei dati):
/// nessun testo sotto 24 px a 1080p, niente fuori dallo schermo a 1280×720, 1920×1080 e 2560×1440, e col controller il focus
/// si muove e si vede color brace. Con una cartella, salva le catture a 1920×1080 (<see cref="UiPicture"/>).
/// </summary>
public static partial class ForgeThemeCheck
{
    public const string ThemePath = "res://scenes/ui/forgia/tema.tres";

    /// <summary>La misura più piccola di un testo a 1080p.</summary>
    public const int SmallestText = 24;

    // La brace del focus, come in prova/genera_tema_forgia.py.
    private static readonly Color Ember = Color.FromHtml("#f08a3c");
    private static readonly Vector2I Base = new(1920, 1080);
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1920, 1080), new(2560, 1440)];
    private static readonly string[] Fonts = ["cinzel", "alegreya_sans", "jetbrains_mono", "pixelify_sans"];
    private static readonly string[] SceneFolders = ["res://scenes/ui", "res://scenes/boot"];

    // Ogni tipo di controllo coi suoi stili: il tema li deve avere tutti, suoi.
    private static readonly (string Type, string[] Styles)[] Dressed =
    [
        ("Button", ["normal", "hover", "pressed", "disabled", "focus"]),
        ("OptionButton", ["normal", "hover", "pressed", "disabled", "focus"]),
        ("CheckBox", ["normal", "hover", "pressed", "disabled", "focus"]),
        ("CheckButton", ["normal", "hover", "pressed", "disabled", "focus"]),
        ("LineEdit", ["normal", "focus", "read_only"]),
        ("TabContainer", ["tab_selected", "tab_unselected", "tab_hovered", "tab_disabled", "tab_focus", "panel"]),
        ("TabBar", ["tab_selected", "tab_unselected", "tab_hovered", "tab_disabled", "tab_focus"]),
        ("PopupMenu", ["panel", "hover"]),
        ("HSlider", ["slider", "grabber_area", "focus"]),
        ("PanelContainer", ["panel"]),
    ];

    private static readonly (string Type, string[] Icons)[] Iconed =
    [
        ("CheckBox", ["checked", "unchecked", "radio_checked", "radio_unchecked"]),
        ("CheckButton", ["checked", "unchecked"]),
        ("HSlider", ["grabber", "grabber_highlight"]),
    ];

    public static async Task<List<string>> Run(Node host, PackedScene mainScene, string? captures)
    {
        var failures = new List<string>();
        var window = host.GetWindow();
        var size = window.Size;
        if (captures is not null)
        {
            Directory.CreateDirectory(captures);
        }

        failures.AddRange(Project());
        failures.AddRange(ScenesDoNotRetouch());
        failures.AddRange(ThemeDressesEveryControl());
        if (failures.Count > 0)
        {
            // Senza il tema le schermate non hanno niente da provare.
            return failures;
        }

        try
        {
            var shots = new Shots(host, captures);
            failures.AddRange(await Samples(host, shots));
            failures.AddRange(await ErrorsScreen(host, shots));
            failures.AddRange(await ToastsScreen(host, shots));
            failures.AddRange(await Screens(host, mainScene, shots));
            failures.AddRange(await AbilityHudCheck.Run(host, mainScene, (root, name, output) => shots.Take(root, name, output: output)));
            failures.AddRange(await ClassKitHudCheck.Run(host, mainScene));
        }
        finally
        {
            window.Size = size;
            await Frames(host, 2);
        }

        return failures;
    }

    private static List<string> Project()
    {
        var failures = new List<string>();
        var theme = ProjectSettings.GetSetting("gui/theme/custom").AsString();
        if (theme != ThemePath || !ThemePath.EndsWith(".tres", StringComparison.Ordinal) || ResourceLoader.Load(ThemePath) is not Theme)
        {
            failures.Add($"forgia: il tema del progetto è «{theme}», non {ThemePath}");
        }

        var (width, height) = (ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32(), ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32());
        var (mode, aspect) = (ProjectSettings.GetSetting("display/window/stretch/mode").AsString(), ProjectSettings.GetSetting("display/window/stretch/aspect").AsString());
        if (width != Base.X || height != Base.Y || mode != "canvas_items" || aspect != "expand")
        {
            failures.Add($"forgia: lo schermo di base è {width}×{height}, {mode}, {aspect}; serve {Base.X}×{Base.Y}, canvas_items, expand");
        }

        foreach (var font in Fonts)
        {
            var folder = $"res://asset/font/{font}";
            var files = DirAccess.GetFilesAt(folder);
            if (!files.Contains("OFL.txt") || !files.Any(file => file.EndsWith(".ttf", StringComparison.Ordinal)))
            {
                failures.Add($"forgia: in {folder} mancano il carattere o la sua OFL.txt");
            }
        }

        if (DirAccess.DirExistsAbsolute("res://scenes/ui/direzioni") || ResourceLoader.Exists("res://test/ui_directions_probe.tscn"))
        {
            failures.Add("forgia: le direzioni di prova (B, C e il tasto T) ci sono ancora");
        }

        return failures;
    }

    private static List<string> ScenesDoNotRetouch()
    {
        var failures = new List<string>();
        foreach (var path in SceneFolders.SelectMany(ScenesUnder))
        {
            var text = Godot.FileAccess.GetFileAsString(path);
            foreach (var forbidden in new[] { "theme_override_colors", "theme_override_font_sizes" })
            {
                if (text.Contains(forbidden, StringComparison.Ordinal))
                {
                    failures.Add($"forgia: {path} ha ancora {forbidden}");
                }
            }
        }

        return failures;
    }

    private static IEnumerable<string> ScenesUnder(string folder)
    {
        foreach (var file in DirAccess.GetFilesAt(folder).Where(file => file.EndsWith(".tscn", StringComparison.Ordinal)))
        {
            yield return $"{folder}/{file}";
        }

        foreach (var inner in DirAccess.GetDirectoriesAt(folder))
        {
            foreach (var path in ScenesUnder($"{folder}/{inner}"))
            {
                yield return path;
            }
        }
    }

    private static List<string> ThemeDressesEveryControl()
    {
        var failures = new List<string>();
        if (ResourceLoader.Load(ThemePath) is not Theme theme)
        {
            return failures;
        }

        foreach (var (type, styles) in Dressed)
        {
            var missing = styles.Where(style => !theme.HasStylebox(style, type)).ToList();
            if (missing.Count > 0)
            {
                failures.Add($"forgia: il tema non veste {type} ({string.Join(", ", missing)})");
            }
        }

        foreach (var (type, icons) in Iconed)
        {
            var missing = icons.Where(icon => !theme.HasIcon(icon, type)).ToList();
            if (missing.Count > 0)
            {
                failures.Add($"forgia: il tema non ha le icone di {type} ({string.Join(", ", missing)})");
            }
        }

        foreach (var type in theme.GetFontSizeTypeList())
        {
            foreach (var name in theme.GetFontSizeList(type))
            {
                if (theme.GetFontSize(name, type) < SmallestText)
                {
                    failures.Add($"forgia: nel tema {type}/{name} è {theme.GetFontSize(name, type)} px");
                }
            }
        }

        if (theme.DefaultFontSize < SmallestText || (theme.HasConstant("font_size", nameof(MarkPainter)) && theme.GetConstant("font_size", nameof(MarkPainter)) < SmallestText))
        {
            failures.Add($"forgia: il testo di base o quello dei segni è sotto {SmallestText} px");
        }

        return failures;
    }

    // Il campionario: i controlli che le schermate di oggi non usano ancora tutti, col tema del progetto.
    private static async Task<List<string>> Samples(Node host, Shots shots)
    {
        var failures = new List<string>();
        var layer = new CanvasLayer();
        var sheet = SampleSheet.Build();
        layer.AddChild(sheet);
        host.AddChild(layer);
        await Resize(host, Base);
        var theme = ResourceLoader.Load<Theme>(ThemePath);
        foreach (var control in Visible(sheet))
        {
            var type = control.GetClass();
            if (control.ThemeTypeVariation.IsEmpty && Dressed.FirstOrDefault(dressed => dressed.Type == type).Styles is { } styles
                && styles.FirstOrDefault(style => control.GetThemeStylebox(style) != theme.GetStylebox(style, type)) is { } wrong)
            {
                failures.Add($"forgia: nel campionario {control.Name} ({type}) non prende «{wrong}» dal tema");
            }
        }

        failures.AddRange(TextsAreBigEnough(sheet, "il campionario"));
        sheet.GetNode<Control>(SampleSheet.FocusedPath).GrabFocus();
        await Frames(host, 2);
        await shots.Take(layer, "campionario");
        host.RemoveChild(layer);
        layer.Free();
        return failures;
    }

    // SNZ-269: gli avvisi piccoli in alto a destra, con l'icona dell'oggetto; sono di più delle righe, e l'ultima li riassume.
    private static async Task<List<string>> ToastsScreen(Node host, Shots shots)
    {
        var stack = GameScenes.Instantiate<ToastStack>("res://scenes/ui/toast_stack.tscn");
        stack.Parameters = new ToastParameters(5, 60, 1, 0);
        host.AddChild(stack);
        await Resize(host, Base);
        string[] items = ["iron_ore", "healing_herb", "healing_potion", "iron_sword", "iron_helmet", "coin"];
        stack.Show([.. items.Select((id, index) => new ToastLine(ItemIcon.Of(new ItemId(id)), $"{id} ×{12 - index} → grande cassa"))]);
        await host.ToSignal(host.GetTree().CreateTimer(0.6), Timer.SignalName.Timeout);
        var failures = TextsAreBigEnough(stack.GetNode<Control>("Column"), "gli avvisi piccoli");
        var shown = stack.Toasts.OfType<Control>().Where(toast => toast.Visible).ToList();
        if (shown.Count != 5 || shown.Any(toast => toast.GetGlobalRect().End.X > Base.X || toast.GetGlobalRect().Position.Y < 0 || toast.GetGlobalRect().GetCenter().X < Base.X / 2f))
        {
            failures.Add($"forgia: gli avvisi piccoli sono {shown.Count} (5 attesi) e stanno a destra, dentro lo schermo");
        }

        await shots.Take(stack, "avvisi-piccoli");
        host.RemoveChild(stack);
        stack.Free();
        return failures;
    }

    private static async Task<List<string>> ErrorsScreen(Node host, Shots shots)
    {
        var screen = GameScenes.Instantiate<ContentErrorsScreen>("res://scenes/boot/content_errors.tscn");
        host.AddChild(screen);
        screen.ShowErrors(
        [
            new ContentError("dati/oggetti.json", "spada_corta", "damage", "invalid_json", "riga 12"),
            new ContentError("dati/nemici.json", "lupo", "loot[0].chance", "missing_file", "dati/bottino.json"),
        ]);
        await Resize(host, Base);
        var failures = TextsAreBigEnough(screen, "la schermata degli errori");
        failures.AddRange(await FitsAtEverySize(host, screen, "la schermata degli errori"));
        await shots.Take(screen, "errori-dei-dati");
        host.RemoveChild(screen);
        screen.Free();
        return failures;
    }

    private static async Task<List<string>> Screens(Node host, PackedScene mainScene, Shots shots)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var characterClass = content.Classes.All.FirstOrDefault(definition => definition.Guard is not null) ?? content.Classes.All[0];
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, "La Forgia", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Ettore"), "Ettore", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        await Resize(host, Base);
        if (main.Menu is not { } menu)
        {
            Stop(host, main);
            return ["forgia: la scena principale non ha il menu"];
        }

        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, menu, "menu", "il menu principale"));
        failures.AddRange(await ControllerFocusIsEmber(host, menu.NewGameButton, menu, "il menu principale"));

        menu.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "continua", "«Continua»"));
        menu.ContinueScreen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);

        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "ospita", "«Ospita»"));
        FakeLobby(menu.HostScreen);
        failures.AddRange(await Look(host, shots, main, menu, "ospita-sala", "la sala di «Ospita»"));
        menu.HostScreen.Picker.BackButton.EmitSignal(BaseButton.SignalName.Pressed);

        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "unisciti", "«Unisciti»"));
        menu.JoinScreen.GetNode<Button>("Back").EmitSignal(BaseButton.SignalName.Pressed);

        menu.OptionsButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "opzioni", "le opzioni"));
        failures.AddRange(await ControllerFocusIsEmber(host, null, menu, "le opzioni"));
        menu.OptionsScreen.GraphicsButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "grafica", "la grafica"));
        menu.OptionsScreen.GraphicsScreen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.OptionsScreen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 2);

        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Inventory is not { } inventory || main.World.GetChild(0) is not TestPlay play)
        {
            failures.Add("forgia: con «Continua» la scena non ha l'inventario");
            Stop(host, main);
            return failures;
        }

        for (var i = 0; i < 600 && main.Loading.Covers; i++)
        {
            await Frames(host, 1);
        }

        await Frames(host, 4);
        failures.AddRange(await InGame(host, shots, main, play, inventory));
        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> InGame(Node host, Shots shots, Main main, TestPlay play, InventoryScreen inventory)
    {
        var failures = new List<string>();
        var crosshair = play.Camera.Crosshair;
        var painter = play.Marks.GetNode<MarkPainter>("Painter");
        if (painter.FontSize < SmallestText)
        {
            failures.Add($"forgia: i nomi dei compagni sono a {painter.FontSize} px");
        }

        // L'invito senza un posto vicino: fermo, col testo d'esempio, perché non si nasconda da sé.
        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.ProcessMode = Node.ProcessModeEnum.Disabled;
        play.AddChild(invite);
        await Frames(host, 1);
        var (shown, marks) = (crosshair.Visible, painter.Marks);
        crosshair.Visible = true;
        painter.Marks =
        [
            new(MarkKind.CompanionInView, new ScreenBox(1180f, 400f, 200f, 44f)) { Text = "Brunilde", Health = 0.65f },
            new(MarkKind.CompanionAway, new ScreenBox(1730f, 470f, 180f, 56f)) { Text = "Aldo · 42 m", Direction = new System.Numerics.Vector2(1f, 0f), Health = -1f },
        ];
        // SNZ-217: due cose a portata, la prima scelta col suo tasto.
        invite.ShowSample([TextTemplateFill("interaction.talk", "name", "Brunilde"), TextTemplateFill("interaction.pick_up", "name", "Pozione")], 0);
        // SNZ-384: la partita è fuori dal dungeon, dove l'HUD non ha le abilità né il rombo; le catture dell'HUD lo mostrano com'è nel dungeon.
        var kitHere = play.PlayerCombat.ClassKitHere;
        play.PlayerCombat.ClassKitHere = () => true;
        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, main, "hud", "l'HUD"));
        crosshair.Visible = shown;
        painter.Marks = marks;
        play.RemoveChild(invite);
        invite.Free();

        inventory.Toggle();
        await Frames(host, 3);
        failures.AddRange(await Look(host, shots, main, inventory, "inventario", "l'inventario"));
        failures.AddRange(await ControllerFocusIsEmber(host, null, inventory, "l'inventario"));
        failures.AddRange(await InventoryGrid(host, shots, main, inventory));
        failures.AddRange(await OpenCorpse(host, shots, main, inventory));
        inventory.Toggle();
        await Frames(host, 2);

        // SNZ-220: il rombo dell'HUD con le pozioni messe dalla griglia, a vita non piena perché il posto sia acceso.
        if (play.PlayerCombat.Combatant is { } fighter)
        {
            var full = fighter.Health.Current;
            fighter.Health.Show(Math.Max(1, fighter.Health.Max * 2 / 3));
            await Frames(host, 2);
            failures.AddRange(await Look(host, shots, main, main, "hud-rombo", "il rombo delle scorciatoie"));
            if (play.Hud.QuickSlots[0].Icon is null || play.Hud.QuickSlots[0].Disabled)
            {
                failures.Add("forgia: con le pozioni nell'inventario il posto in alto del rombo è vuoto o spento");
            }

            fighter.Health.Show(full);
        }

        play.PlayerCombat.ClassKitHere = kitHere;

        // SNZ-216: la schermata della fucina, coi riquadri delle ricette, il deposito e lo zaino.
        if (main.Crafting is not { } crafting)
        {
            failures.Add("forgia: la scena non ha la schermata della fucina");
        }
        else
        {
            crafting.Open(new Sanzen.Core.Data.Ids.StructureId("forge"));
            await Frames(host, 3);
            failures.AddRange(await Look(host, shots, main, crafting, "fucina", "la fucina"));
            failures.AddRange(await ControllerFocusIsEmber(host, null, crafting, "la fucina"));
            crafting.Close();
            await Frames(host, 2);

            // SNZ-276: il lavoro a mano, nelle quattro fasi dell'elmo, la conferma di «Smetti» e l'esito; le catture sopra le viste dagli occhi
            // di SNZ-277 (mockups/proposte/snz-277), perché il motore headless il mondo non lo disegna.
            failures.AddRange(await Handwork(host, shots, main));

            // SNZ-253: il Laboratorio, con le sue schede.
            crafting.Open(new Sanzen.Core.Data.Ids.StructureId("laboratory"));
            await Frames(host, 3);
            failures.AddRange(await Look(host, shots, main, crafting, "laboratorio", "il laboratorio"));
            crafting.Close();
            await Frames(host, 2);
        }

        // SNZ-351: l'albero della classe, per ogni classe base, con nodi sbloccati, disponibili e bloccati.
        failures.AddRange(await ClassTreeShots(host, shots, main, play));

        // SNZ-308: la finestra del dialogo, col fabbro.
        if (main.Dialogue is not { } dialogue || !dialogue.Open("blacksmith"))
        {
            failures.Add("forgia: la scena non ha la finestra del dialogo, o il fabbro non parla");
        }
        else
        {
            await Frames(host, 3);
            failures.AddRange(await Look(host, shots, main, dialogue, "dialogo", "il dialogo"));
            failures.AddRange(await ControllerFocusIsEmber(host, null, dialogue, "il dialogo"));
            dialogue.Close();
            await Frames(host, 2);
        }

        // SNZ-368: la bacheca della gilda, il bancone della segretaria e il diario piccolo dell'HUD.
        failures.AddRange(await QuestBoard(host, shots, main, play));

        main.OpenGameMenu();
        await Frames(host, 2);
        if (main.GameMenu is not { } menu)
        {
            failures.Add("forgia: il menu in partita non si apre");
            return failures;
        }

        failures.AddRange(await Look(host, shots, main, menu, "menu-di-gioco", "il menu in partita"));
        failures.AddRange(await ControllerFocusIsEmber(host, menu.ResumeButton, menu, "il menu in partita"));
        ShowPage(menu, menu.Invite);
        menu.InviteCode.Text = "SZN-4F7Q-K2M9-RX8T";
        failures.AddRange(await Look(host, shots, main, menu, "menu-di-gioco-invito", "l'invito del menu in partita"));
        ShowPage(menu, menu.Confirm);
        menu.ConfirmText.Text = menu.Tr("game_menu.closes_for_all");
        failures.AddRange(await Look(host, shots, main, menu, "menu-di-gioco-conferma", "la conferma del menu in partita"));
        ShowPage(menu, menu.Home);
        menu.OptionsButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await Look(host, shots, main, menu, "menu-di-gioco-opzioni", "le opzioni in partita"));
        menu.Close();
        await Frames(host, 2);

        main.Loading.Cover("place.campo_base.name");
        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, main.Loading, "caricamento", "«Caricamento…»"));
        main.Loading.Uncover();
        return failures;
    }

    // SNZ-81: la griglia con oggetti di ogni misura, l'arma indossata, la cintura e una pila a terra; poi un oggetto preso che entra
    // (verde) e uno che non entra (rosso), e la stessa schermata in inglese.
    private static async Task<List<string>> InventoryGrid(Node host, Shots shots, Main main, InventoryScreen screen)
    {
        if (screen.Carried is not { } carried || main.Simulation?.Content is not { } content)
        {
            return ["forgia: l'inventario non ha il personaggio"];
        }

        var inventory = carried.Inventory;
        foreach (var placed in inventory.Placed.ToList())
        {
            inventory.Set(inventory.SlotAt(placed.X, placed.Y), null);
        }

        var items = content.Items;
        var weapon = items.All.FirstOrDefault(item => item.Kind == Sanzen.Core.Data.Definitions.ItemKind.Weapon && item.ClassTags.Any(carried.CharacterClass.Tags.Contains));
        var layout = new (int X, int Y, string Id, int Quantity)[]
        {
            (0, 0, "leather_armor", 1), (2, 0, "short_bow", 1), (4, 0, "iron_sword", 1), (5, 0, "iron_ore", 14), (6, 0, "iron_ore", 20),
            (7, 0, "healing_potion", 4), (2, 1, "coin", 250), (5, 1, "iron_ore", 3), (0, 2, "iron_sword", 1),
        };
        foreach (var (x, y, id, quantity) in layout)
        {
            if (items.TryGet(new Sanzen.Core.Data.Ids.ItemId(id), out var item) && inventory.Fits(inventory.SlotAt(x, y), item.Id))
            {
                inventory.Set(inventory.SlotAt(x, y), new Sanzen.Core.Rules.Inventory.ItemPile(Guid.NewGuid(), item.Id, quantity));
            }
        }

        if (weapon is not null && inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == weapon.Id) is var worn and >= 0)
        {
            screen.Grid.Choose(worn);
            screen.EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        screen.Exchange?.Drop(inventory.SlotAt(5, 1));
        screen.Toggle();
        screen.Toggle();
        await Frames(host, 3);
        screen.SlotButtons[inventory.SlotAt(5, 0)].GrabFocus();
        var failures = await Look(host, shots, main, screen, "inventario-griglia", "la griglia dell'inventario");

        // Pannelli verticali ai lati: l'inventario e ciò che sta a terra lasciano libera almeno metà dello schermo.
        var width = screen.GetViewportRect().Size.X;
        var taken = screen.Panel.GetGlobalRect().Size.X + (screen.NearbySection.Visible ? screen.NearbySection.GetGlobalRect().Size.X : 0f);
        if (!screen.NearbySection.Visible || taken > width / 2f || screen.Panel.GetGlobalRect().Position.X < width / 2f)
        {
            failures.Add($"forgia: l'inventario e la pila a terra occupano {taken} px su {width} ({screen.Panel.GetGlobalRect().Size.X} + {screen.NearbySection.GetGlobalRect().Size.X}), o la pila a terra non si vede");
        }

        // Presa l'armatura per la sua cella in alto a sinistra, il riquadro verde sulle celle libere della terza riga.
        screen.SlotButtons[0].GrabFocus();
        screen.Grid.Choose(0);
        screen.SlotButtons[inventory.SlotAt(3, 2)].GrabFocus();
        await Frames(host, 2);
        if (screen.Grid.Aim.ThemeTypeVariation != "DropFits")
        {
            failures.Add($"forgia: l'armatura presa sulle celle libere non è verde ({screen.Grid.Aim.ThemeTypeVariation})");
        }

        failures.AddRange(await Look(host, shots, main, screen, "inventario-presa", "l'armatura presa"));
        screen.SlotButtons[inventory.SlotAt(4, 0)].GrabFocus();
        screen.Grid.Choose(inventory.SlotAt(4, 0));
        await Frames(host, 2);
        if (screen.Grid.Aim.ThemeTypeVariation != "DropBlocked")
        {
            failures.Add($"forgia: l'armatura presa sopra la spada non è rossa ({screen.Grid.Aim.ThemeTypeVariation})");
        }

        failures.AddRange(await Look(host, shots, main, screen, "inventario-non-entra", "l'armatura che non entra"));
        screen.Grid.Release();
        Sanzen.Boot.Localization.SetLanguage("en", persist: false);
        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, screen, "inventario-en", "l'inventario in inglese"));
        Sanzen.Boot.Localization.SetLanguage("it", persist: false);
        await Frames(host, 2);
        return failures;
    }

    // SNZ-240: due corpi vicini, se ne apre uno con E: al centro la sua griglia, trasparente, accanto allo zaino; l'altro non si vede.
    private static async Task<List<string>> OpenCorpse(Node host, Shots shots, Main main, InventoryScreen screen)
    {
        if (main.Simulation?.Content is not { } content)
        {
            return ["forgia: la partita non ha i dati"];
        }

        Sanzen.Core.Rules.Inventory.ItemPile Pile(string id, int quantity) => new(Guid.NewGuid(), new Sanzen.Core.Data.Ids.ItemId(id), quantity);
        var exchange = new FakeExchange();
        var realExchange = screen.Exchange;
        var goblin = TranslationServer.Translate(Sanzen.Core.Data.Localization.ContentTextKeys.NameKey("species", content.Species.All[0].Id.Value)).ToString();
        exchange.Corpses.Add(new Sanzen.Gameplay.CorpseInReach(71, goblin, [Pile("coin", 37), Pile("iron_sword", 1), Pile("healing_potion", 2), Pile("leather_armor", 1), Pile("iron_ore", 6)], IsEnemy: true, Key: Guid.NewGuid()));
        exchange.Corpses.Add(new Sanzen.Gameplay.CorpseInReach(72, "Ettore", [Pile("short_bow", 1)], Key: Guid.NewGuid()));
        if (screen.Visible)
        {
            screen.Toggle();
        }

        screen.Exchange = exchange;
        screen.OpenCorpse(71);
        await Frames(host, 3);
        var failures = new List<string>();
        if (screen.CorpseTitles.Count != 1 || !screen.Loot.Visible)
        {
            failures.Add($"forgia: con due corpi vicini se ne vedono {screen.CorpseTitles.Count}");
        }

        failures.AddRange(await Look(host, shots, main, screen, "corpo-aperto", "il corpo aperto"));
        Sanzen.Boot.Localization.SetLanguage("en", persist: false);
        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, screen, "corpo-aperto-en", "il corpo aperto in inglese"));
        Sanzen.Boot.Localization.SetLanguage("it", persist: false);
        screen.Toggle();
        screen.Toggle();
        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, screen, "inventario-con-i", "l'inventario aperto con I, senza corpi"));
        screen.Exchange = realExchange;
        await Frames(host, 2);
        return failures;
    }

    private static string TextTemplateFill(string key, string name, string value) =>
        Sanzen.Core.Data.Localization.TextTemplate.Fill(TranslationServer.Translate(key), new Dictionary<string, string> { [name] = value });

    private static void ShowPage(GameMenu menu, Control page)
    {
        foreach (var each in menu.Panel.GetChildren().OfType<Control>())
        {
            each.Visible = each == page;
        }
    }

    // La sala di «Ospita» con dei valori d'esempio, senza aprire la rete: è una fotografia.
    private static void FakeLobby(HostScreen screen)
    {
        screen.Picker.Visible = false;
        screen.Lobby.Visible = true;
        screen.LobbyTitle.Text = TextTemplateFill("menu.host.lobby_title", "name", "La Forgia");
        screen.InviteCode.Text = "SZN-4F7Q-K2M9-RX8T";
        screen.RelayStatus.Text = screen.Tr("menu.host.relay_open");
        screen.RelayStatus.Visible = true;
        screen.PortStatus.Text = TextTemplateFill("menu.host.port_open", "port", "59500");
        screen.Addresses.Text = Sanzen.Core.Data.Localization.TextTemplate.Fill(screen.Tr("menu.host.addresses"), new Dictionary<string, string> { ["addresses"] = "192.168.1.20", ["port"] = "59500" });
        screen.Players.Text = Sanzen.Core.Data.Localization.TextTemplate.Fill(screen.Tr("menu.host.players"), new Dictionary<string, string> { ["count"] = "2", ["max"] = "4" });
        screen.CopyButton.GrabFocus();
    }

    // Una schermata: i testi abbastanza grandi, dentro lo schermo alle tre misure, e la cattura.
    private static async Task<List<string>> Handwork(Node host, Shots shots, Main main)
    {
        if (main.Handwork is not { } handwork)
        {
            return ["forgia: la scena non ha il lavoro a mano"];
        }

        var failures = new List<string>();
        var helmet = new Sanzen.Core.Data.Ids.RecipeId("iron_helmet");
        // SNZ-338: gli avvisi, con i secondi dall'inizio della fase (negativi): quello della colata dopo il mantice, e quello della martellatura.
        var numbers = main.Simulation!.Content.Parameters.Crafting.Handwork;
        var toPour = numbers.NoticeSeconds + numbers.Smelt.BellowsSeconds;
        (int Phase, double Seconds, int Presses, string Name, string View, string What)[] samples =
        [
            (0, 2.2, 6, "lavoro-fusione", "04-mantice-occhi-1-leva-su", "la fusione"),
            (0, -(toPour + 0.4), 0, "lavoro-avviso-colata", "06-colata-occhi-1-dritto", "l'avviso della colata"),
            (0, toPour + 0.6, 0, "lavoro-colata", "07-colata-occhi-2-versa", "la colata"),
            (1, -0.4, 0, "lavoro-avviso-martellatura", "01-martellata-occhi-1-alzato", "l'avviso della martellatura"),
            (1, 0.62, 0, "lavoro-martellatura", "01-martellata-occhi-1-alzato", "la martellatura"),
            (2, 1.9, 0, "lavoro-tempra", "08-tempra-occhi-1-colore", "la tempra"),
            (3, 0.35, 0, "lavoro-ribattini", "11-rivetti-occhi-1-pronto", "i ribattini"),
        ];
        foreach (var (phase, seconds, presses, name, view, what) in samples)
        {
            handwork.ShowSample(helmet, phase, seconds, presses);
            failures.AddRange(await Look(host, shots, main, handwork, name, what, view));
            if (!handwork.Gauge.IsVisibleInTree() || handwork.HintLabel.Text.Length == 0 || handwork.TitleLabel.Text.Length == 0)
            {
                failures.Add($"forgia: nel lavoro a mano, {what} senza indicatore, titolo o indicazione («{handwork.TitleLabel.Text}», «{handwork.HintLabel.Text}»)");
            }

            if (handwork.NoticePanel.IsVisibleInTree() != seconds < 0 || (seconds < 0 && handwork.NoticeLabel.Text.Length == 0))
            {
                failures.Add($"forgia: nel lavoro a mano, {what}: l'avviso si vede {handwork.NoticePanel.IsVisibleInTree()} («{handwork.NoticeLabel.Text}»)");
            }
        }

        // SNZ-284, il Laboratorio: il mortaio, il calderone mescolato, l'alambicco con le gocce limpide e la boccetta che si riempie, l'esito
        // con le boccette, «Smetti» prima del versamento.
        var potion = new Sanzen.Core.Data.Ids.RecipeId("greater_healing_potion");
        var notice = numbers.NoticeSeconds;
        (int Phase, double Seconds, string Name, string What, HandworkGaugeKind Gauge)[] laboratory =
        [
            (0, -0.4, "laboratorio-avviso-mortaio", "l'avviso del mortaio", HandworkGaugeKind.Ring),
            (0, 3.05, "laboratorio-mortaio", "il mortaio", HandworkGaugeKind.Ring),
            (1, -0.4, "laboratorio-avviso-calderone", "l'avviso del calderone", HandworkGaugeKind.Brew),
            (1, 4.0, "laboratorio-calderone", "il calderone", HandworkGaugeKind.Brew),
            (2, 0.9, "laboratorio-alambicco-torbide", "l'alambicco con le gocce torbide", HandworkGaugeKind.Distill),
            (2, numbers.Distill.HeadSeconds[1] + 0.5, "laboratorio-alambicco-limpide", "l'alambicco con le gocce limpide", HandworkGaugeKind.Distill),
            (2, numbers.Distill.HeadSeconds[1] + numbers.Distill.HeartSeconds + notice + 0.5, "laboratorio-boccetta", "la boccetta che si riempie", HandworkGaugeKind.Distill),
        ];
        foreach (var (phase, seconds, name, what, gauge) in laboratory)
        {
            handwork.ShowSample(potion, phase, seconds, 0, wellPlayed: true);
            failures.AddRange(await Look(host, shots, main, handwork, name, what));
            if (!handwork.Gauge.IsVisibleInTree() || handwork.Gauge.Kind != gauge || handwork.HintLabel.Text.Length == 0 || handwork.TitleLabel.Text.Length == 0)
            {
                failures.Add($"forgia: nel Laboratorio, {what} con l'indicatore {handwork.Gauge.Kind} e non {gauge}, «{handwork.TitleLabel.Text}», «{handwork.HintLabel.Text}»");
            }
        }

        handwork.ShowSample(potion, 0, 1.0, 0, wellPlayed: true);
        handwork.ShowSampleStop();
        failures.AddRange(await Look(host, shots, main, handwork, "laboratorio-smetti", "la conferma di «Smetti» al mortaio"));
        handwork.ShowSampleResult(Sanzen.Core.Data.Definitions.ItemGrade.Masterwork, 96, 30, 1);
        failures.AddRange(await Look(host, shots, main, handwork, "laboratorio-esito", "l'esito della pozione"));
        if (!handwork.ResultLines.Any(line => line.Text.Contains("2 boccette", StringComparison.Ordinal)))
        {
            failures.Add($"forgia: l'esito della pozione non dice le due boccette ({string.Join(" | ", handwork.ResultLines.Select(line => line.Text))})");
        }

        handwork.ShowSample(helmet, 3, 0.35, 0);
        handwork.ShowSampleStop();
        failures.AddRange(await Look(host, shots, main, handwork, "lavoro-smetti", "la conferma di «Smetti»", "11-rivetti-occhi-1-pronto"));
        failures.AddRange(await ControllerFocusIsEmber(host, handwork.StopButton, handwork, "la conferma di «Smetti»"));
        handwork.ShowSampleResult(Sanzen.Core.Data.Definitions.ItemGrade.Fine, 84, 24);
        failures.AddRange(await Look(host, shots, main, handwork, "lavoro-esito", "l'esito del lavoro a mano", "12-rivetti-occhi-2-colpo"));
        handwork.HideSample();
        await Frames(host, 2);
        return failures;
    }

    private static async Task<List<string>> Look(Node host, Shots shots, Main main, Node root, string name, string what, string? view = null)
    {
        await Frames(host, 2);
        var failures = TextsAreBigEnough(root, what);
        failures.AddRange(await FitsAtEverySize(host, root, what));
        await shots.Take(main, name, view);
        return failures;
    }

    private static List<string> TextsAreBigEnough(Node root, string what)
    {
        var small = Visible(root)
            .Where(control => control is Label or Button or LineEdit or TabBar or TabContainer or TextEdit)
            .Where(control => control.GetThemeFontSize("font_size") < SmallestText)
            .Select(control => $"{control.Name} {control.GetThemeFontSize("font_size")} px")
            .ToList();
        return small.Count == 0 ? [] : [$"forgia: in {what} ci sono testi sotto {SmallestText} px: {string.Join(", ", small.Take(5))}"];
    }

    // Col controller il focus si muove, e la voce che lo prende ha il bordo color brace.
    private static async Task<List<string>> ControllerFocusIsEmber(Node host, Control? first, Node root, string what)
    {
        first?.GrabFocus();
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.DpadDown, Pressed = true });
        var viewport = host.GetViewport();
        if (viewport.GuiGetFocusOwner() is not { } focus || !root.IsAncestorOf(focus) || focus == first)
        {
            return [$"forgia: in {what} la croce in giù del controller non sposta il focus ({viewport.GuiGetFocusOwner()?.Name})"];
        }

        // Una cella della griglia (SNZ-81) non disegna il focus da sola: lo disegna il riquadro del cursore, alla misura della pila sotto.
        var style = (focus.GetParent()?.GetParent() is InventoryGrid grid
            ? grid.CursorFrame.Visible ? grid.CursorFrame.GetThemeStylebox("panel") : null
            : focus.GetThemeStylebox("focus")) as StyleBoxFlat;
        var width = style is null ? 0 : Math.Max(Math.Max(style.BorderWidthLeft, style.BorderWidthRight), Math.Max(style.BorderWidthTop, style.BorderWidthBottom));
        return style is not null && width >= 2 && Near(style.BorderColor, Ember)
            ? []
            : [$"forgia: in {what} il focus di {focus.Name} non è un bordo color brace"];
    }

    // Il tema scrive i colori con quattro cifre: basta che siano quelli a meno di un centesimo.
    private static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) < 0.01f && Math.Abs(a.G - b.G) < 0.01f && Math.Abs(a.B - b.B) < 0.01f && Math.Abs(a.A - b.A) < 0.01f;

    // Niente esce dallo schermo: ogni Control visibile sta dentro, alle tre misure; lo schermo di base resta 1920×1080.
    private static async Task<List<string>> FitsAtEverySize(Node host, Node root, string what)
    {
        var failures = new List<string>();
        foreach (var size in Sizes)
        {
            await Resize(host, size);
            var view = host.GetViewport().GetVisibleRect();
            if (!view.Size.IsEqualApprox(Base))
            {
                failures.Add($"forgia: a {size.X}×{size.Y} lo schermo dell'interfaccia è {view.Size} e non {Base.X}×{Base.Y}");
            }

            var outside = Visible(root)
                .Where(control => control.Size is { X: > 0f, Y: > 0f } && Seen(control) is { } seen && !view.Grow(1f).Encloses(seen))
                .Select(control => $"{control.Name} {control.GetGlobalRect()}")
                .ToList();
            if (outside.Count > 0)
            {
                failures.Add($"forgia: a {size.X}×{size.Y} {what} esce dallo schermo: {string.Join(", ", outside.Take(5))}");
            }
        }

        await Resize(host, Base);
        return failures;
    }

    // Ciò che si vede di un Control: dentro una ScrollContainer solo la parte nella sua finestra, perché il resto si scorre (SNZ-217: lo schema
    // dei comandi delle opzioni ha più righe di quante ne stanno); nulla se è tutto fuori dalla finestra.
    private static Rect2? Seen(Control control)
    {
        var rect = control.GetGlobalRect();
        for (var parent = control.GetParent(); parent is not null; parent = parent.GetParent())
        {
            if (parent is ScrollContainer scroll)
            {
                var window = scroll.GetGlobalRect();
                if (!window.Intersects(rect))
                {
                    return null;
                }

                rect = window.Intersection(rect);
            }
        }

        return rect;
    }

    private static IEnumerable<Control> Visible(Node node)
    {
        if (node is CanvasItem { Visible: false } || node is CanvasLayer { Visible: false })
        {
            yield break;
        }

        if (node is Control control)
        {
            yield return control;
        }

        for (var i = 0; i < node.GetChildCount(); i++)
        {
            foreach (var inner in Visible(node.GetChild(i)))
            {
                yield return inner;
            }
        }
    }

    private static async Task Resize(Node host, Vector2I size)
    {
        host.GetWindow().Size = size;
        await Frames(host, 2);
        host.GetWindow().Size = size;
        await Frames(host, 2);
    }

    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        if (released is InputEventJoypadButton button)
        {
            button.Pressed = false;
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

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = false;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    // SNZ-351: a ogni classe base i punti dei primi due nodi senza prerequisiti, più 3; i due si sbloccano, così l'albero ha i tre aspetti.
    private static async Task<List<string>> ClassTreeShots(Node host, Shots shots, Main main, TestPlay play)
    {
        var failures = new List<string>();
        if (main.ClassTree is not { } screen || play.Play is not { } own)
        {
            failures.Add("forgia: la scena non ha la schermata dell'albero della classe");
            return failures;
        }

        var progression = own.Simulation.State.Progression;
        var book = ClassBook.Empty;
        var bases = own.Simulation.Content.Classes.All.Where(each => each.Parent is null).ToList();
        foreach (var characterClass in bases)
        {
            var firsts = characterClass.Tree.Where(node => node.Requires.Count == 0).Take(2).ToList();
            book = ClassTrees.AddPoints(book, characterClass.Id, firsts.Sum(node => node.Cost) + 3);
            foreach (var node in firsts)
            {
                book = ClassTrees.Unlock(book, characterClass, node.Id).Value;
            }

            // SNZ-351: la configurazione con un posto scelto alla gilda, così la cattura ha posti pieni e vuoti.
            if (characterClass.Abilities.Count > 1)
            {
                book = ClassLoadouts.Assign(book, characterClass, 2, characterClass.Abilities[1], own.Simulation.Content.Parameters.Combat.AbilitySlots).Value;
            }
        }

        var before = progression.ProgressOf(own.CharacterId);
        progression.Track(own.CharacterId, before with { Classes = book });
        screen.Open();
        foreach (var characterClass in bases)
        {
            screen.ShowClass(characterClass.Id);
            await Frames(host, 3);
            failures.AddRange(await Look(host, shots, main, screen, $"albero-{characterClass.Id.Value}", $"l'albero di {characterClass.Id.Value}"));
        }

        failures.AddRange(await ControllerFocusIsEmber(host, null, screen, "l'albero della classe"));
        screen.Close();
        progression.Track(own.CharacterId, before);
        await Frames(host, 2);
        return failures;
    }

    // Le catture, se c'è una cartella: il mondo 3D non si disegna, al suo posto una sfumatura.
    private sealed class Shots(Node host, string? folder)
    {
        // output: la misura dello schermo della cattura; il disegno è sempre a 1920×1080 (lo schermo di base, canvas_items) e si riduce a quella misura.
        public async Task Take(Node root, string name, string? view = null, Vector2I? output = null)
        {
            if (folder is null)
            {
                return;
            }

            await Frames(host, 2);
            var picture = new UiPicture(Base);
            var eyes = view is null ? null : Image.LoadFromFile(ProjectSettings.GlobalizePath($"res://../mockups/proposte/snz-277/{view}.png"));
            if (eyes is not null)
            {
                picture.Backdrop(eyes);
            }
            else
            {
                picture.Backdrop(new Color(0.42f, 0.5f, 0.56f), new Color(0.3f, 0.32f, 0.26f));
            }

            picture.Paint(root);
            var path = Path.Combine(folder, $"{name}.png");
            var image = picture.ToImage();
            if (output is { } screen && screen != Base)
            {
                image.Resize(screen.X, screen.Y, Image.Interpolation.Lanczos);
            }

            var error = image.SavePng(path);
            GD.Print($"[test-interfaccia] cattura {path}: {error}");
        }
    }
}
