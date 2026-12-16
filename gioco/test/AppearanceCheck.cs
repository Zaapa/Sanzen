using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-121, coi dati e i modelli veri: ogni vestito dei dati si porta, è legato alle ossa del corpo base e si
/// tinge tutto; i personaggi uguali dividono materiali e texture, e dopo l'avvio non se ne fanno di nuovi; un aspetto che non
/// si può portare diventa quello di partenza. Poi la schermata: sta nella finestra in tutte e due le lingue, ogni scelta si
/// cambia con la tastiera o il controller e si vede subito, il personaggio si gira, «A caso», e «Crea» salva ciò che si vede.
/// SNZ-195: le scelte stanno nelle schede, le tinte sono campioni della tavolozza col colore della tinta, e la voce scelta è premuta.
/// </summary>
public static class AppearanceCheck
{
    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private static readonly StringName Accept = "ui_accept";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        Localization.SetLanguage("it", persist: false);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await Frames(host, 2);
        if (main.Wardrobe is not { } wardrobe || main.Menu is not { } menu)
        {
            failures.Add("aspetto: la scena principale non ha il menu e chi veste i personaggi");
        }
        else
        {
            failures.AddRange(EveryWearableFollowsTheBody(wardrobe));
            failures.AddRange(EqualCharactersShareTheirTextures(wardrobe));
            failures.AddRange(AWrongLookIsTheStartingOne(wardrobe));
            failures.AddRange(await HairCheck.Run(host, wardrobe));
            failures.AddRange(await TheScreenShowsWhatIsChosen(host, main, menu, wardrobe));
        }

        host.RemoveChild(main);
        main.Free();
        return failures;
    }

    private static List<string> EveryWearableFollowsTheBody(Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var body = GameScenes.Instantiate<ModularRig>(BodyScene);
        var starting = Appearances.Starting(wardrobe.Content);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var own = skeleton.GetBoneCount();
        foreach (var wearable in wardrobe.Content.Wearables.All)
        {
            var slot = Enum.Parse<AppearanceSlot>(wearable.Part.ToString());
            wardrobe.Dress(body, AppearanceSlots.With(starting, slot, wearable.Id.Value));
            var worn = Wardrobe.Worn(body, wearable.Part);
            if (wearable.Model is null || worn is null)
            {
                if (wearable.Model is not null || worn is not null)
                {
                    failures.Add($"aspetto: {wearable.Id} ha il modello «{wearable.Model}» e addosso c'è «{worn?.Name}»");
                }

                continue;
            }

            // Legato alle ossa del corpo per nome, coi loro riposi: fermo non si sposta, e poi segue ogni posa.
            for (var bind = 0; bind < worn.Skin.GetBindCount(); bind++)
            {
                var bone = skeleton.FindBone(worn.Skin.GetBindName(bind));
                if (bone < 0 || !(skeleton.GetBoneGlobalRest(bone) * worn.Skin.GetBindPose(bind)).IsEqualApprox(Transform3D.Identity))
                {
                    failures.Add($"aspetto: {wearable.Id} è legato male all'osso «{worn.Skin.GetBindName(bind)}»");
                }
            }

            // I capelli lunghi e le barbe lunghe hanno in più le ossa loro (SNZ-145, SNZ-151).
            if (worn.Skin.GetBindCount() < own || (wearable.Part is not (WearablePart.Hair or WearablePart.Beard) && worn.Skin.GetBindCount() != own) || worn.GetNodeOrNull(worn.Skeleton) != skeleton)
            {
                failures.Add($"aspetto: {wearable.Id} non segue lo scheletro del corpo ({worn.Skin.GetBindCount()} ossa, scheletro {worn.Skeleton})");
            }

            // Con una tinta nessun colore chiave resta sulla texture, e quella importata non cambia.
            var tones = wardrobe.Content.Dyes.Get(new DyeId(AppearanceSlots.Chosen(starting, wearable.Part == WearablePart.Beard ? AppearanceSlot.HairDye : slot + 1))).Tones;
            var (before, after) = (Colors(worn.Mesh.SurfaceGetMaterial(0)), Colors(worn.GetSurfaceOverrideMaterial(0)));
            if (after.Overlaps(DyeDef.ClothKeys) || !after.Contains(tones[1]) || !before.Contains(DyeDef.ClothKeys[1]))
            {
                failures.Add($"aspetto: {wearable.Id} non si tinge: prima {string.Join(" ", before)}, dopo {string.Join(" ", after)}");
            }
        }

        body.Free();
        return failures;
    }

    private static List<string> EqualCharactersShareTheirTextures(Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var prepared = wardrobe.Tints.Count;
        ModularRig[] bodies = [.. Enumerable.Range(0, 4).Select(_ => GameScenes.Instantiate<ModularRig>(BodyScene))];
        for (var turn = 0; turn < 200; turn++)
        {
            wardrobe.Dress(bodies[turn % bodies.Length], Appearances.Random(wardrobe.Content, new Random(turn).Next));
        }

        if (wardrobe.Tints.Count != prepared || prepared == 0)
        {
            failures.Add($"aspetto: vestendo i personaggi le texture tinte passano da {prepared} a {wardrobe.Tints.Count}: all'avvio non erano tutte pronte");
        }

        var same = Appearances.Starting(wardrobe.Content) with { Beard = Appearances.Of(wardrobe.Content, WearablePart.Beard)[^1].Id };
        foreach (var body in bodies)
        {
            wardrobe.Dress(body, same);
        }

        var parts = new[] { WearablePart.Hair, WearablePart.Beard, WearablePart.Top, WearablePart.Bottom, WearablePart.Shoes };
        if (parts.Any(part => bodies.Select(body => Wardrobe.Worn(body, part)?.GetSurfaceOverrideMaterial(0)).Distinct().Count() != 1)
            || bodies.Select(body => body.GetNode<MeshInstance3D>("Model/Skeleton3D/Mesh").GetSurfaceOverrideMaterial(0)).Distinct().Count() != 1)
        {
            failures.Add("aspetto: quattro personaggi uguali non dividono i materiali tinti");
        }

        foreach (var body in bodies)
        {
            body.Free();
        }

        return failures;
    }

    private static List<string> AWrongLookIsTheStartingOne(Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var body = GameScenes.Instantiate<ModularRig>(BodyScene);
        var starting = Appearances.Starting(wardrobe.Content);
        foreach (var look in new[] { null, starting with { Top = new WearableId("crown_of_thorns") }, starting with { Skin = default }, starting with { HairDye = starting.TopDye } })
        {
            wardrobe.Dress(body, look);
            if (body.Look != starting || Wardrobe.Worn(body, WearablePart.Top) is null)
            {
                failures.Add($"aspetto: {look?.ToString() ?? "nessun aspetto"} non diventa quello di partenza ma {body.Look}");
            }
        }

        // Una barba che non c'è, anche addosso a chi ne aveva una: nessuna barba, e il resto com'era.
        var own = starting with { Hair = Appearances.Of(wardrobe.Content, WearablePart.Hair)[1].Id, Beard = Appearances.Of(wardrobe.Content, WearablePart.Beard)[^1].Id };
        wardrobe.Dress(body, own);
        var had = Wardrobe.Worn(body, WearablePart.Beard);
        wardrobe.Dress(body, own with { Beard = new WearableId("beard_of_bees") });
        if (had is null || Wardrobe.Worn(body, WearablePart.Beard) is not null || body.Look != own with { Beard = starting.Beard })
        {
            failures.Add($"aspetto: una barba che non c'è dà {body.Look}");
        }

        body.Free();
        return failures;
    }

    private static async Task<List<string>> TheScreenShowsWhatIsChosen(Node host, Main main, MainMenu menu, Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var screen = menu.CharacterCreation;
        var picker = screen.Look;
        menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        Write(menu.NewGameScreen.NameEdit, "Aspetto");
        menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        foreach (var language in new[] { "en", "it" })
        {
            Localization.SetLanguage(language, persist: false);
            await Frames(host, 2);
            var (width, height) = (ProjectSettings.GetSetting("display/window/size/viewport_width", 1152).AsInt32(), ProjectSettings.GetSetting("display/window/size/viewport_height", 648).AsInt32());

            // Con la voce più lunga di ogni scelta: la schermata non cambia misura, né esce dalla finestra.
            var size = screen.GetCombinedMinimumSize();
            foreach (var tab in CreationTabs.All)
            {
                screen.ShowTab(tab);
                foreach (var slot in CreationTabs.SlotsOf(tab))
                {
                    foreach (var option in picker.OptionsOf(slot))
                    {
                        option.EmitSignal(BaseButton.SignalName.Pressed);
                        size = size.Max(screen.GetCombinedMinimumSize());
                    }
                }
            }

            screen.ShowTab(CreationTab.Lineage);
            picker.Restart();

            GD.Print($"[test-game] creazione in {language}: {size.X:0}×{size.Y:0} in {width}×{height}");
            if (size.X > width || size.Y > height)
            {
                failures.Add($"aspetto: in {language} la creazione misura {size}, la finestra {width}×{height}");
            }

            // Ogni testo delle scelte, delle schede e dell'anteprima è tradotto.
            var lists = CreationTabs.All.Select(tab => (Node)screen.TabList(tab)).Append(picker);
            foreach (var label in lists.SelectMany(list => list.FindChildren("*", nameof(Label), true, false)).OfType<Label>().Where(label => label.Atr(label.Text) == label.Text))
            {
                failures.Add($"aspetto: in {language} «{label.Text}» non è tradotto");
            }

            foreach (var tab in CreationTabs.All)
            {
                var title = screen.Tabs.GetTabTitle((int)tab);
                if (screen.Atr(title) == title)
                {
                    failures.Add($"aspetto: in {language} la scheda {tab} si chiama «{title}»");
                }
            }
        }

        if (picker.Chosen != Appearances.Starting(wardrobe.Content) || picker.Body.Look != picker.Chosen)
        {
            failures.Add($"aspetto: la schermata non si apre sull'aspetto di partenza: {picker.Chosen}");
        }

        // Ogni scelta nella sua scheda, col focus e la conferma (tastiera o controller): cambia subito il personaggio, e solo
        // quella; la voce scelta, e lei sola, resta premuta. Le tinte sono campioni col colore della tinta, senza testo.
        foreach (var tab in CreationTabs.All)
        {
            screen.ShowTab(tab);
            foreach (var slot in CreationTabs.SlotsOf(tab))
            {
                var before = picker.Chosen!;
                var options = picker.OptionsOf(slot);
                var ids = AppearanceSlots.Choices(wardrobe.Content, slot);
                var at = ids.ToList().IndexOf(AppearanceSlots.Chosen(before, slot));
                if (options.Count != ids.Count || at < 0 || !options[at].ButtonPressed || options.Count(option => option.ButtonPressed) != 1)
                {
                    failures.Add($"aspetto: {slot} ha {options.Count} voci per {ids.Count} nei dati, e premute {options.Count(option => option.ButtonPressed)}");
                    continue;
                }

                if (AppearanceSlots.IsDye(slot) && options.Select((option, index) => (option, index)).Any(pair => pair.option is not ColorSwatch swatch
                    || swatch.Text.Length != 0 || swatch.Tone != new Color(wardrobe.Content.Dyes.Get(new DyeId(ids[pair.index])).MainTone)))
                {
                    failures.Add($"aspetto: le voci di {slot} non sono campioni col colore della loro tinta");
                }

                var next = options[(at + 1) % options.Count];
                next.GrabFocus();
                Press(menu);
                var expected = AppearanceSlots.Step(wardrobe.Content, before, slot, 1);
                if (menu.GetViewport().GuiGetFocusOwner() != next || picker.Chosen != expected || picker.Body.Look != expected || (expected == before && ids.Count > 1)
                    || picker.NameOf(slot).Text != AppearanceSlots.NameKey(slot, AppearanceSlots.Chosen(expected, slot)) || !next.ButtonPressed || options[at].ButtonPressed)
                {
                    failures.Add($"aspetto: la voce dopo su {slot} dà {picker.Chosen} e il personaggio ha {picker.Body.Look}, atteso {expected}");
                }

                options[at].GrabFocus();
                Press(menu);
                if (picker.Chosen != before || picker.Body.Look != before || !options[at].ButtonPressed)
                {
                    failures.Add($"aspetto: la voce di prima su {slot} non riporta a {before}");
                }
            }
        }

        screen.ShowTab(CreationTab.Lineage);

        // SNZ-147: la faccia si vede anche qui, si muove, ed è quella scelta.
        if (picker.Body.Mounted(Wardrobe.FaceSocket) is not { } face || !face.IsVisibleInTree() || face.SceneFilePath.GetFile().GetBaseName() != wardrobe.Content.Eyes.Get(picker.Chosen!.Eyes).Model
            || CharacterFace.Of(picker.Body)?.Motion is null)
        {
            failures.Add("aspetto: nell'anteprima non c'è la faccia scelta");
        }

        failures.AddRange(EveryHairAndTheFace_StayInThePreview(picker, wardrobe));
        failures.AddRange(await TheCharacterTurns(host, menu, picker));
        foreach (var tab in CreationTabs.All)
        {
            screen.ShowTab(tab);
            failures.AddRange(await EveryButtonIsReachedByArrows(host, menu, screen));
        }

        // Senza capelli il loro colore non si sceglie; con una barba sì, che lo prende.
        Pick(picker, wardrobe, AppearanceSlot.Hair, hair => hair.Model is null);
        Pick(picker, wardrobe, AppearanceSlot.Beard, beard => beard.Model is null);
        if (picker.OptionsOf(AppearanceSlot.HairDye).Any(swatch => !swatch.Disabled) || Wardrobe.Worn(picker.Body, WearablePart.Hair) is not null)
        {
            failures.Add("aspetto: senza capelli il colore dei capelli si può scegliere");
        }

        Pick(picker, wardrobe, AppearanceSlot.Beard, beard => beard.Model is not null);
        if (picker.OptionsOf(AppearanceSlot.HairDye).Any(swatch => swatch.Disabled) || Wardrobe.Worn(picker.Body, WearablePart.Beard) is null)
        {
            failures.Add("aspetto: senza capelli ma con la barba il suo colore non si può scegliere");
        }

        var looks = new HashSet<CharacterAppearance?>();
        for (var turn = 0; turn < 20; turn++)
        {
            picker.RandomButton.GrabFocus();
            Press(menu);
            looks.Add(picker.Body.Look);
        }

        if (looks.Count < 5 || looks.Any(look => !Appearances.IsValid(wardrobe.Content, look)))
        {
            failures.Add($"aspetto: «A caso» venti volte dà {looks.Count} aspetti");
        }

        // «Crea»: il personaggio salvato, e quello nella partita, hanno ciò che si vedeva.
        var chosen = picker.Chosen;
        Write(screen.CharacterNameEdit, "Aiko");
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 3);
        var store = new CampaignStore(SaveLocation.OpenStorage(), wardrobe.Content);
        var saved = store.List().Select(entry => entry.Campaign).FirstOrDefault(campaign => campaign?.Name == "Aspetto")?.Characters[0].Appearance;
        var player = main.World.GetChildCount() > 0 ? main.World.GetChild(0).GetNodeOrNull<ModularRig>("Player/Body") : null;
        if (saved != chosen || player?.Look != chosen)
        {
            failures.Add($"aspetto: scelto {chosen}, salvato {saved}, in partita {player?.Look}");
        }

        return failures;
    }

    // La prima voce di una scelta che va bene a <paramref name="wanted"/>, col clic.
    private static void Pick(AppearancePicker picker, Wardrobe wardrobe, AppearanceSlot slot, Func<WearableDef, bool> wanted)
    {
        var ids = AppearanceSlots.Choices(wardrobe.Content, slot).ToList();
        var at = ids.FindIndex(id => wanted(wardrobe.Content.Wearables.Get(new WearableId(id))));
        picker.OptionsOf(slot)[at].EmitSignal(BaseButton.SignalName.Pressed);
    }

    // Frecce e croce davvero: da un solo punto di partenza, spingendo le quattro direzioni da ogni controllo raggiunto, si arriva a
    // tutti quelli della scheda aperta.
    private static async Task<List<string>> EveryButtonIsReachedByArrows(Node host, MainMenu menu, CharacterCreationScreen screen)
    {
        var all = screen.FindChildren("*", nameof(Button), true, false).OfType<Button>()
            .Where(button => button.IsVisibleInTree() && !button.Disabled && button.FocusMode == Control.FocusModeEnum.All)
            .ToList();
        var start = screen.BackButton;
        start.GrabFocus();
        var reached = new HashSet<Control> { start };
        var queue = new Queue<Control>();
        queue.Enqueue(start);
        string[] directions = ["ui_left", "ui_right", "ui_up", "ui_down"];
        while (queue.Count > 0)
        {
            var from = queue.Dequeue();
            foreach (var direction in directions)
            {
                from.GrabFocus();
                menu.GetViewport().PushInput(new InputEventAction { Action = direction, Pressed = true });
                menu.GetViewport().PushInput(new InputEventAction { Action = direction, Pressed = false });
                await Frames(host, 1);
                if (menu.GetViewport().GuiGetFocusOwner() is { } owner && reached.Add(owner))
                {
                    queue.Enqueue(owner);
                }
            }
        }

        return all.Where(button => !reached.Contains(button)).Select(button => $"aspetto: con frecce e croce non si raggiunge {button.GetPath()}").ToList();
    }

    // SNZ-147 e SNZ-145: girando il personaggio le scarpe, la faccia e ogni capigliatura, anche la più alta, stanno nel riquadro dell'anteprima.
    private static List<string> EveryHairAndTheFace_StayInThePreview(AppearancePicker picker, Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var (body, turned, look) = (picker.Body, picker.Body.Rotation, picker.Body.Look!);
        var viewport = body.GetViewport();
        var (camera, size) = (viewport.GetCamera3D(), viewport.GetVisibleRect().Size);
        var (highest, name) = (float.MaxValue, string.Empty);
        foreach (var hair in wardrobe.Content.Wearables.All.Where(wearable => wearable.Part is WearablePart.Hair or WearablePart.Beard))
        {
            wardrobe.Dress(body, hair.Part == WearablePart.Hair ? look with { Hair = hair.Id } : look with { Beard = hair.Id });
            for (var angle = 0; angle < 8; angle++)
            {
                body.Rotation = new Vector3(0f, angle * Mathf.Pi / 4f, 0f);
                foreach (var mesh in new[] { Wardrobe.Worn(body, WearablePart.Hair), Wardrobe.Worn(body, WearablePart.Beard), Wardrobe.Worn(body, WearablePart.Shoes), body.Mounted(Wardrobe.FaceSocket)!.GetNode<MeshInstance3D>("Skeleton3D/Mesh") }.OfType<MeshInstance3D>())
                {
                    var vertices = mesh.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    foreach (var corner in vertices.Select(vertex => camera.UnprojectPosition(mesh.GlobalTransform * vertex)))
                    {
                        (highest, name) = corner.Y < highest ? (corner.Y, hair.Id.Value) : (highest, name);
                        if (!new Rect2(Vector2.Zero, size).HasPoint(corner))
                        {
                            failures.Add($"aspetto: nell'anteprima {hair.Id} girato di {angle * 45}° esce dal riquadro ({corner} in {size})");
                            break;
                        }
                    }
                }
            }
        }

        GD.Print($"[test-game] anteprima: il punto più alto è {name}, a {highest:0} pixel dal bordo su {size.Y:0}");
        wardrobe.Dress(body, look);
        body.Rotation = turned;
        return failures;
    }

    private static async Task<List<string>> TheCharacterTurns(Node host, MainMenu menu, AppearancePicker picker)
    {
        var failures = new List<string>();
        foreach (var (button, sign) in new[] { (picker.TurnLeftButton, -1f), (picker.TurnRightButton, 1f) })
        {
            picker.Body.Rotation = Vector3.Zero;
            button.GrabFocus();
            menu.GetViewport().PushInput(new InputEventAction { Action = Accept, Pressed = true });
            var step = picker.Body.Rotation.Y;
            await Frames(host, 4);
            var held = picker.Body.Rotation.Y;
            menu.GetViewport().PushInput(new InputEventAction { Action = Accept, Pressed = false });
            await Frames(host, 2);
            var released = picker.Body.Rotation.Y;
            await Frames(host, 2);
            if (step * sign <= 0f || (held - step) * sign <= 0f || !Mathf.IsEqualApprox(picker.Body.Rotation.Y, released))
            {
                failures.Add($"aspetto: {button.GetPath()} gira di {step}, tenuto arriva a {held}, lasciato va da {released} a {picker.Body.Rotation.Y}");
            }
        }

        // La levetta destra.
        picker.Body.Rotation = Vector3.Zero;
        Input.ActionPress("aim_right");
        await Frames(host, 3);
        Input.ActionRelease("aim_right");
        if (picker.Body.Rotation.Y <= 0f)
        {
            failures.Add("aspetto: la levetta destra non gira il personaggio");
        }

        // Il mouse: col tasto premuto lo trascina, senza no.
        picker.Body.Rotation = Vector3.Zero;
        // L'evento parla in pixel della finestra; l'interfaccia è scalata da 1920 × 1080 (SNZ-75): 20 pixel dell'interfaccia.
        var viewport = menu.GetViewport();
        var at = viewport.GetFinalTransform() * picker.View.GetGlobalRect().GetCenter();
        var drag = viewport.GetFinalTransform().BasisXform(new Vector2(20f, 0f));
        viewport.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = drag });
        var moved = picker.Body.Rotation.Y;
        viewport.PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left, Pressed = true });
        viewport.PushInput(new InputEventMouseMotion { Position = at + drag, GlobalPosition = at + drag, Relative = drag, ButtonMask = MouseButtonMask.Left });
        var dragged = picker.Body.Rotation.Y;
        viewport.PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = false });
        if (!Mathf.IsZeroApprox(moved) || dragged <= 0f)
        {
            failures.Add($"aspetto: passando il mouse il personaggio si gira di {moved}, trascinandolo di {dragged}");
        }

        return failures;
    }

    private static HashSet<string> Colors(Material material)
    {
        var image = ((StandardMaterial3D)material).AlbedoTexture.GetImage();
        var colors = new HashSet<string>();
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                if (image.GetPixel(x, y) is { A: > 0f } color)
                {
                    colors.Add($"#{color.ToHtml(false)}");
                }
            }
        }

        return colors;
    }

    private static void Write(LineEdit edit, string text)
    {
        edit.Text = text;
        edit.EmitSignal(LineEdit.SignalName.TextChanged, text);
    }

    private static void Press(MainMenu menu)
    {
        menu.GetViewport().PushInput(new InputEventAction { Action = Accept, Pressed = true });
        menu.GetViewport().PushInput(new InputEventAction { Action = Accept, Pressed = false });
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
