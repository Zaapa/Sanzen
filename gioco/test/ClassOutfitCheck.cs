using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 delle classi addosso (SNZ-5), coi dati e i modelli veri: ogni classe dà i pezzi della sua scena, coi colori loro; cambiandola
/// non ne resta nessuno, e una che non c'è non ne dà; una nuova si aggiunge coi soli dati. Poi l'anteprima della creazione, che li contiene
/// tutti, la partita creata e riaperta, la preparazione del luogo, il colpo con la spada in mano e il velo della schivata.
/// </summary>
public sealed class ClassOutfitCheck
{
    private const string DataDirectory = "res://dati";
    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private const string CampaignName = "Classi";
    private readonly List<string> _failures = [];
    private readonly Node _host;
    private readonly Main _main;

    private ClassOutfitCheck(Node host, Main main) => (_host, _main) = (host, main);

    private Wardrobe Wardrobe => _main.Wardrobe!;

    private ContentDb Content => Wardrobe.Content;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return [$"classi: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        var check = new ClassOutfitCheck(host, main);
        try
        {
            await check.Frames(2);
            check.EveryClassWearsItsScene();
            check.ANewClassNeedsOnlyData();
            await check.ThePreviewShowsTheClass();
            foreach (var definition in check.Content.Classes.All)
            {
                await check.TheCharacterWearsIt_CreatedAndReopened(definition);
            }
        }
        finally
        {
            main.Session.Leave();
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return check._failures;
    }

    private void EveryClassWearsItsScene()
    {
        var body = Body();
        var tints = Wardrobe.Tints.Count;
        foreach (var definition in Content.Classes.All)
        {
            Wardrobe.Outfits.Wear(body, definition.Id.Value);
            var scene = GD.Load<PackedScene>($"res://scenes/visual/{definition.Visual}.tscn").Instantiate<ModularRig>();
            var wanted = scene.Modules.Select(module => $"{module.Key}={module.Value.ResourcePath}").Order().ToList();
            var held = scene.GetNode<Node3D>("Model/Skeleton3D/AttachWeapon/Weapon");
            var bone = held.GetParent<BoneAttachment3D>().BoneName;
            Expect(body.Outfit?.Class == definition.Id && wanted.Count > 0 && Pieces(body).SequenceEqual(wanted), $"{definition.Id} ha addosso {string.Join(", ", Pieces(body))}, la sua scena dice {string.Join(", ", wanted)}");
            var hands = Hands(body);
            Expect(definition.ShowsWeapon
                    ? hands.Count == 1 && hands[0].BoneName == bone && hands[0].GetChild<Node3D>(0).SceneFilePath == held.SceneFilePath && hands[0].GetChild<Node3D>(0).Transform.IsEqualApprox(held.Transform)
                    : hands.Count == 0,
                $"{definition.Id} ha {hands.Count} armi in mano, showsWeapon {definition.ShowsWeapon}");

            // Coi colori della classe, e non con la tinta della pelle; nell'anteprima e mentre si gioca non nasce nessuna texture.
            var shapes = body.Outfit?.Shapes ?? [];
            Expect(shapes.Count >= wanted.Count && shapes.OfType<MeshInstance3D>().All(shape => shape.GetActiveMaterial(0) == shape.Mesh.SurfaceGetMaterial(0)), $"{definition.Id}: i pezzi non hanno il materiale del loro modello");
            Expect(shapes.All(shape => shape.SortingOffset > Clothes(body).Max(cloth => cloth.SortingOffset)), $"{definition.Id}: sfumando, i pezzi non si disegnano dopo i vestiti");

            // Vestirsi di nuovo, anche con un'altra pelle, non li toglie né li tinge.
            Wardrobe.Dress(body, body.Look! with { Skin = Appearances.Of(Content, DyeUse.Skin).Last().Id });
            Wardrobe.Dress(body, null);
            Expect(Pieces(body).SequenceEqual(wanted) && (body.Outfit?.Shapes ?? []).SequenceEqual(shapes), $"{definition.Id}: cambiando aspetto cambiano i pezzi");
            var veil = new StandardMaterial3D();
            HitFlash.Veil(body.GetNode<GeometryInstance3D>("Model/Skeleton3D/Mesh"), veil);
            Expect(shapes.Count > 0 && shapes.All(shape => shape.MaterialOverlay == veil), $"{definition.Id}: il velo della schivata lascia fuori i pezzi");
            HitFlash.Veil(body.GetNode<GeometryInstance3D>("Model/Skeleton3D/Mesh"), null);
            scene.Free();

            // Dalla rete può arrivare una classe che qui non c'è, o niente: nessun errore, nessun pezzo, e il personaggio resta vestito.
            foreach (var unknown in new[] { "una classe che non c'è", string.Empty, null })
            {
                Wardrobe.Outfits.Wear(body, definition.Id.Value);
                Wardrobe.Outfits.Wear(body, unknown);
                Expect(body.Outfit is null && Pieces(body).Count == 0 && Hands(body).Count == 0 && body.Mounted(Wardrobe.FaceSocket) is not null && Clothes(body).Count >= 4, $"dopo {definition.Id}, la classe «{unknown}» lascia {Pieces(body).Count} pezzi e {Hands(body).Count} armi");
            }
        }

        Expect(Wardrobe.Tints.Count == tints, $"mettere i pezzi delle classi porta le texture tinte da {tints} a {Wardrobe.Tints.Count}");
        body.Free();
    }

    private void ANewClassNeedsOnlyData()
    {
        const string Classes = """{ "entries": [ { "id": "guardian", "visual": "warrior", "showsWeapon": true }, { "id": "monk" } ] }""";
        var loaded = ContentLoader.Load(MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string> { ["classi.json"] = Classes }));
        if (!loaded.IsSuccess)
        {
            _failures.Add($"classi: i dati con una classe nuova hanno errori: {loaded.Errors[0]}");
            return;
        }

        var outfits = new ClassOutfits(loaded.Value);
        var body = Body();
        outfits.Wear(body, "guardian");
        Expect(Pieces(body).Count > 0 && Hands(body).Count == 1, "una classe nuova scritta solo nei dati non ha i pezzi della sua scena");
        outfits.Wear(body, "monk");
        Expect(Pieces(body).Count == 0 && Hands(body).Count == 0, "una classe senza scena ha dei pezzi");
        body.Free();
    }

    private async Task ThePreviewShowsTheClass()
    {
        var screen = _main.Menu!.CharacterCreation;
        _main.Menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var body = screen.Look.Body;
        Expect(body.Outfit?.Class == Content.Classes.All[0].Id, $"la creazione si apre con {Content.Classes.All[0].Id} scelto e addosso {body.Outfit?.Class}");
        var turned = body.Rotation;
        var viewport = body.GetViewport();
        var (camera, frame) = (viewport.GetCamera3D(), new Rect2(Vector2.Zero, viewport.GetVisibleRect().Size));
        for (var index = screen.ClassButtons.Count - 1; index >= 0; index--)
        {
            screen.ClassButtons[index].ButtonPressed = true;
            await Frames(1);
            var id = Content.Classes.All[index].Id;
            Expect(body.Outfit?.Class == id && Pieces(body).Count > 0, $"scelto {id}, nell'anteprima si vede {body.Outfit?.Class}");
            screen.Look.RandomButton.EmitSignal(BaseButton.SignalName.Pressed);
            Expect(body.Outfit?.Class == id, $"«A caso» cambia la classe: {body.Outfit?.Class}");
            var seen = new Rect2(frame.GetCenter(), Vector2.Zero);
            for (var angle = 0; angle < 16; angle++)
            {
                body.Rotation = new Vector3(0f, angle * Mathf.Tau / 16f, 0f);
                foreach (var mesh in (body.Outfit?.Shapes ?? []).OfType<MeshInstance3D>())
                {
                    foreach (var vertex in mesh.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                    {
                        seen = seen.Expand(camera.UnprojectPosition(mesh.GlobalTransform * vertex));
                    }
                }
            }

            GD.Print($"[test-game] anteprima di {id}: i pezzi stanno in {seen} su {frame.Size}");
            Expect(frame.Encloses(seen), $"girando {id} nell'anteprima i suoi pezzi escono dal riquadro: {seen} in {frame.Size}");
        }

        body.Rotation = turned;
        screen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
    }

    private async Task TheCharacterWearsIt_CreatedAndReopened(ClassDef definition)
    {
        var menu = _main.Menu!;
        menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        var screen = menu.CharacterCreation;
        Write(screen.CampaignNameEdit, $"{CampaignName} {definition.Id}");
        Write(screen.CharacterNameEdit, "Aiko");
        screen.ClassButtons[Content.Classes.All.ToList().IndexOf(definition)].ButtonPressed = true;
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);

        // Sotto «Caricamento…» si disegnano i pezzi di ogni classe, pieni e mentre sfumano: in rete compaiono con chi entra.
        var samples = Play.Camera.GetNodeOrNull("Samples")?.GetChildren().OfType<ModularRig>().Select(sample => sample.Outfit).OfType<WornOutfit>().ToList() ?? [];
        foreach (var other in Content.Classes.All)
        {
            var shapes = samples.Where(outfit => outfit.Class == other.Id).SelectMany(outfit => outfit.Shapes).ToList();
            Expect(shapes.Any(shape => shape.Transparency > 0f) && shapes.Any(shape => shape.Transparency <= 0f && shape.MaterialOverlay is not null), $"aprendo la partita non si preparano i pezzi di {other.Id}");
        }

        await Frames(10);
        IsWorn(definition, "appena creato");
        if (PlayerBody.Outfit is { } outfit)
        {
            BodyFade.Show(PlayerBody, 0.5f);
            Expect(outfit.Shapes.All(shape => Mathf.IsEqualApprox(shape.Transparency, 0.5f)), $"{definition.Id}: con la camera addosso i pezzi non sfumano col corpo");
            BodyFade.Show(PlayerBody, 0f);
        }

        // Con la spada in mano si colpisce con la spada, anche senza un'arma nell'inventario; senza, si tirano pugni come prima.
        var animator = Play.Player.Animator;
        animator.IsArmed = false;
        animator.PlayAttack();
        Expect(animator.Motion!.Hit == "attack" == definition.ShowsWeapon, $"{definition.Id}, senza un'arma indossata, colpisce con «{animator.Motion.Hit}»");

        await BackToTheMenu();
        menu = _main.Menu!;
        menu.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var row = menu.ContinueScreen.RowTexts.ToList().FindIndex(text => text.Contains($"{CampaignName} {definition.Id}", StringComparison.Ordinal));
        menu.ContinueScreen.CampaignButtons[row].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(10);
        IsWorn(definition, "riaperto il salvataggio");
        await BackToTheMenu();
    }

    private TestPlay Play => _main.World.GetChild<TestPlay>(0);

    private ModularRig PlayerBody => Play.Player.GetNode<ModularRig>("Body");

    private void IsWorn(ClassDef definition, string when) =>
        Expect(PlayerBody.Outfit?.Class == definition.Id && Pieces(PlayerBody).Count > 0 && Hands(PlayerBody).Count == (definition.ShowsWeapon ? 1 : 0),
            $"{when}, {definition.Id} ha addosso {PlayerBody.Outfit?.Class} con {Pieces(PlayerBody).Count} pezzi");

    private async Task BackToTheMenu()
    {
        _main.OpenGameMenu();
        _main.GameMenu!.ReturnButton.EmitSignal(BaseButton.SignalName.Pressed);
        for (var frame = 0; frame < 120 && _main.Menu is null; frame++)
        {
            await Frames(1);
        }

        await Frames(2);
    }

    private ModularRig Body()
    {
        var body = GameScenes.Instantiate<ModularRig>(BodyScene);
        Wardrobe.Dress(body, null);
        return body;
    }

    // Ciò che c'è davvero sui socket, faccia esclusa: «socket=modello».
    private static List<string> Pieces(ModularRig body) =>
        [.. from socket in body.FindChildren("socket_*", nameof(Marker3D), true, false)
            from piece in socket.GetChildren()
            where socket.Name != Wardrobe.FaceSocket && piece is Node3D && !string.IsNullOrEmpty(piece.SceneFilePath)
            let text = $"{socket.Name}={piece.SceneFilePath}"
            orderby text
            select text];

    private static List<BoneAttachment3D> Hands(ModularRig body) =>
        [.. body.GetNode("Model/Skeleton3D").GetChildren().OfType<BoneAttachment3D>().Where(hand => hand.Name.ToString().StartsWith(ClassOutfits.HandPrefix, StringComparison.Ordinal))];

    private static List<MeshInstance3D> Clothes(ModularRig body) =>
        [.. body.GetNode("Model/Skeleton3D").GetChildren().OfType<MeshInstance3D>().Where(mesh => mesh.Name.ToString().StartsWith(Wardrobe.NodePrefix, StringComparison.Ordinal))];

    private static void Write(LineEdit edit, string text)
    {
        edit.Text = text;
        edit.EmitSignal(LineEdit.SignalName.TextChanged, text);
    }

    private void Expect(bool isRight, string failure)
    {
        if (!isRight)
        {
            _failures.Add($"classi: {failure}");
        }
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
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
