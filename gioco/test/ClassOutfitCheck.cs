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
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 delle classi addosso (SNZ-5), coi dati e i modelli veri: ogni classe dà i pezzi della sua scena, coi colori loro; cambiandola
/// non ne resta nessuno, e una che non c'è non ne dà; una nuova si aggiunge coi soli dati. Poi l'anteprima della creazione, senza classe
/// (SNZ-352), la partita creata con la classe di partenza, senza armi al campo base e in città e con la classe nel piano 1 del dungeon, e
/// riaperta; la preparazione del luogo, e, dove la classe vale, per ogni classe base il colpo con la spada in mano e il velo della schivata. E i pezzi di ciò che si
/// indossa (SNZ-209): sui loro socket accanto a quelli della classe, coi colori loro, senza ripetere un pezzo che la classe ha già lì.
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

    /// <summary>Il nome con cui la prova delle armi in mano (SNZ-392) si lancia da sola: <c>strumenti/test-game -Solo armi-in-mano</c>.</summary>
    public const string HeldSoloName = "armi-in-mano";

    /// <summary>Il nome con cui la prova intera si lancia da sola (SNZ-352): <c>strumenti/test-game -Solo classi</c>.</summary>
    public const string SoloName = "classi";

    /// <summary>Solo la prova delle armi in mano (SNZ-392), che non apre partite.</summary>
    public static async Task<List<string>> RunHeld(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        var check = new ClassOutfitCheck(host, main);
        try
        {
            await check.Frames(2);
            check.TheHeldWeaponIsSeen();
            await check.Frames(1);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
        }

        return check._failures;
    }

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
            check.TheWornPiecesAreSeen();
            check.TheHeldWeaponIsSeen();
            await check.ThePreviewHasNoClass();
            await check.TheNewCharacterIsUnarmedOutsideTheDungeon();
            foreach (var definition in check.Content.Classes.All.Where(each => each.Parent is null))
            {
                await check.TheWeaponComesOutWhereTheClassCounts(definition);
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
            var held = scene.GetNode("Model/Skeleton3D").GetChildren().OfType<BoneAttachment3D>().Where(mount => mount.Owner == scene && mount.Name.ToString().StartsWith("Attach", StringComparison.Ordinal)).Select(mount => mount.GetChild<Node3D>(0)).ToList();
            Expect(body.Outfit?.Class == definition.Id && wanted.Count > 0 && Pieces(body).SequenceEqual(wanted), $"{definition.Id} ha addosso {string.Join(", ", Pieces(body))}, la sua scena dice {string.Join(", ", wanted)}");
            Expect(held.Count > 0 && body.Outfit?.Weapons.Count == held.Count && held.All(piece => body.Outfit.Weapons.Any(worn => worn.Piece.SceneFilePath == piece.SceneFilePath && worn.InHand.IsEqualApprox(piece.Transform))), $"{definition.Id} porta {body.Outfit?.Weapons.Count} armi, la sua scena {held.Count}");
            Expect(body.Outfit is { IsDrawn: false } && AreStowed(body), $"{definition.Id} nasce con le armi in mano");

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
                Expect(body.Outfit is null && Pieces(body).Count == 0 && Mounts(body).Count == 0 && body.Mounted(Wardrobe.FaceSocket) is not null && Clothes(body).Count >= 4, $"dopo {definition.Id}, la classe «{unknown}» lascia {Pieces(body).Count} pezzi e {Mounts(body).Count} armi");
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
        Expect(Pieces(body).Count > 0 && AreStowed(body), "una classe nuova scritta solo nei dati non ha i pezzi della sua scena");
        outfits.Wear(body, "monk");
        Expect(Pieces(body).Count == 0 && Mounts(body).Count == 0, "una classe senza scena ha dei pezzi");
        body.Free();
    }

    // SNZ-352 (la persona, 19/12/2026): alla creazione la classe non si sceglie, e l'anteprima mostra il personaggio coi vestiti di base, senza armi
    // né armatura di classe, anche dopo «A caso».
    private async Task ThePreviewHasNoClass()
    {
        var screen = _main.Menu!.CharacterCreation;
        _main.Menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        _main.Menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var body = screen.Look.Body;
        Expect(body.Outfit is null && Mounts(body).Count == 0 && Clothes(body).Count >= 4, $"la creazione si apre con addosso i pezzi di {body.Outfit?.Class} ({Mounts(body).Count} armi)");
        screen.Look.RandomButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(1);
        Expect(body.Outfit is null && Mounts(body).Count == 0, $"«A caso» mette addosso i pezzi di {body.Outfit?.Class}");
        screen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        _main.Menu.NewGameScreen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
    }

    // SNZ-352: il personaggio nuovo nasce con la classe di partenza, ma fuori dal dungeon (campo base, città) non ha armi né pezzi della classe;
    // nel piano 1, dal portale dell'altare, li ha, con le armi riposte. Poi, dove la classe vale, la spada esce in combattimento, per ogni classe base.
    private async Task TheNewCharacterIsUnarmedOutsideTheDungeon()
    {
        var menu = _main.Menu!;
        menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        var screen = menu.CharacterCreation;
        Write(menu.NewGameScreen.NameEdit, CampaignName);
        menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        Write(screen.CharacterNameEdit, "Aiko");
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);

        // Sotto «Caricamento…» si disegnano i pezzi di ogni classe, pieni e mentre sfumano: in rete compaiono con chi entra.
        var samples = Play.Camera.GetNodeOrNull("Samples")?.GetChildren().OfType<ModularRig>().Select(sample => sample.Outfit).OfType<WornOutfit>().ToList() ?? [];
        foreach (var other in Content.Classes.All)
        {
            var shapes = samples.Where(outfit => outfit.Class == other.Id).SelectMany(outfit => outfit.Shapes).ToList();
            Expect(shapes.Any(shape => shape.Transparency > 0f) && shapes.Any(shape => shape.Transparency <= 0f && shape.MaterialOverlay is not null), $"aprendo la partita non si preparano i pezzi di {other.Id}");
        }

        var starting = Content.Classes.Get(new ClassId(CharacterChoices.From(Content).StartingClass!));
        Expect(_main.Campaign?.Characters.Single().CharacterClass == starting.Id, $"il personaggio nuovo non ha la classe di partenza {starting.Id}: {_main.Campaign?.Characters.Single().CharacterClass}");
        if (Play.Places is not { } places || Play.GetNodeOrNull<LevelTrial>("LevelTrial") is not { Floors.Floors: { } floors } trial)
        {
            Expect(false, "la partita nuova non ha i luoghi o i piani del dungeon");
            await BackToTheMenu();
            return;
        }

        var atCamp = await Until(() => places.Current?.Level.Kind == Sanzen.Core.Levels.LevelKind.BaseCamp && places.Level is { Visible: true }, 900);
        await PhysicsFrames(3);
        Expect(atCamp, $"la partita nuova non comincia al campo base: in {places.Current?.Name}");
        IsUnarmed("al campo base");

        var town = trial.Floors!.Biome!.ExitTo!;
        var altar = places.Map.AltarOf(town)!.Value;
        var altarPoint = places.Map.PointOf(altar.Place, altar.At);
        Play.Player.PutBack(new Vector3(altarPoint.X, altarPoint.Y, altarPoint.Z));
        var inTown = await Until(() => places.Current?.Name == town && places.Level is { Visible: true }, 900);
        await PhysicsFrames(3);
        Expect(inTown, $"il personaggio non arriva in {town}: in {places.Current?.Name}");
        IsUnarmed($"in {town}");

        if (places.Invite?.Spots.FirstOrDefault(spot => spot.Marker?.Kind == Sanzen.Core.Levels.LevelMarkerKind.Portal) is not { } portal)
        {
            Expect(false, $"in {town} davanti all'altare non c'è il portale");
            await BackToTheMenu();
            return;
        }

        portal.Use();
        await RunClassCheck.EnterWithTheProposedClass(_host, _main); // SNZ-350: la scelta della classe della run, con quella proposta
        var first = floors.PlaceOf(1);
        var arrived = await Until(() => trial.Level?.Plan.Level.Name == first && trial.Arrival is { } at && Play.Player.GlobalPosition.DistanceTo(at) < 3f, 900);
        await PhysicsFrames(3);
        Expect(arrived, $"dal portale il personaggio non arriva nel piano {first}");
        IsWorn(starting, $"nel piano {first} del dungeon");
        await BackToTheMenu();

        // Riaperta la partita, la classe è ancora quella di partenza, addosso solo dove vale.
        menu = _main.Menu!;
        menu.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var row = menu.ContinueScreen.RowTexts.ToList().FindIndex(text => text.Contains(CampaignName, StringComparison.Ordinal));
        menu.ContinueScreen.CampaignButtons[row].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(10);
        await PhysicsFrames(3);
        var here = Play.ClassKitAt?.Invoke(PlayerBody.GlobalPosition) ?? true;
        Expect(_main.Campaign?.Characters.Single().CharacterClass == starting.Id && (PlayerBody.Outfit?.Class == starting.Id) == here,
            $"riaperta la partita il personaggio è {_main.Campaign?.Characters.Single().CharacterClass}, con addosso {PlayerBody.Outfit?.Class} dove la classe {(here ? "vale" : "non vale")}");
        await BackToTheMenu();
    }

    // Con ogni classe base, come la darà l'altare (SNZ-350): finché l'altare non c'è, la partita si crea già con quella. Dove la classe vale (qui la dà
    // la prova, al campo base) i pezzi, la sfumatura e la spada che esce in combattimento; tolta la prova, al campo base di nuovo niente.
    private async Task TheWeaponComesOutWhereTheClassCounts(ClassDef definition)
    {
        var member = new CampaignMember(_main.Session.MemberId, "Prova");
        var choices = CharacterChoices.From(Content);
        var character = new NewCharacter(Guid.NewGuid(), member, "Aiko", new RaceId(choices.Races[0].Id), definition.Id, new JobId(choices.Jobs[0].Id), new CharacterLocation("test_play", 0f, 0f, 0f));
        var created = NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), Content), Content, Guid.NewGuid(), $"{CampaignName} {definition.Id}", character, GameVersion.Current, DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            Expect(false, $"la partita con {definition.Id} non si crea: {created.Errors[0]}");
            return;
        }

        _main.EnterCampaign(created.Value, character.CharacterId);
        await Frames(10);
        var kitAt = Play.ClassKitAt;
        Play.ClassKitAt = _ => true;
        await PhysicsFrames(3);
        IsWorn(definition, "dove la classe vale");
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
        Expect(animator.Motion!.Hit == "attack_draw" == definition.ShowsWeapon, $"{definition.Id}, senza un'arma indossata, colpisce con «{animator.Motion.Hit}»");
        await Frames(60);
        await TheWeaponComesOutInAFight(definition);
        Play.ClassKitAt = kitAt;
        await PhysicsFrames(3);
        if (Play.Places?.Current?.Level.Kind == Sanzen.Core.Levels.LevelKind.BaseCamp)
        {
            IsUnarmed($"con {definition.Id}, tolta la prova, al campo base");
        }

        await BackToTheMenu();
    }

    private async Task PhysicsFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void IsUnarmed(string where) =>
        Expect(PlayerBody.Outfit is null && Mounts(PlayerBody).Count == 0 && Pieces(PlayerBody).Count == 0,
            $"{where} il personaggio ha addosso i pezzi di {PlayerBody.Outfit?.Class}: {Mounts(PlayerBody).Count} armi, {string.Join(", ", Pieces(PlayerBody))}");

    private async Task<bool> Until(Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
        {
            await Frames(1);
        }

        return condition();
    }

    // Le armi riposte, coi comandi e i colpi veri: si passa il tempo a mano, e ogni volta le armi sono tutte da una parte.
    private async Task TheWeaponComesOutInAFight(ClassDef definition)
    {
        var (combat, parameters) = (Play.PlayerCombat, Content.Parameters.Combat);
        void Pass(double seconds)
        {
            combat._PhysicsProcess(seconds);
            for (var time = 0.0; time < Math.Min(seconds, 1.2); time += 1.0 / 60)
            {
                Play.Player.Animator._Process(1.0 / 60);
                Expect(AreStowed(PlayerBody) || AreInHand(PlayerBody) || AreOnTheWay(PlayerBody), $"{definition.Id}: armi doppie, sparite o a metà");
            }
        }

        void Press() => combat._UnhandledInput(new InputEventAction { Action = "draw_weapon", Pressed = true });

        Pass(parameters.SheatheAfterSeconds + 1);
        Expect(AreStowed(PlayerBody), $"{definition.Id}: le armi non sono riposte fuori dal combattimento");
        Press();
        Pass(0.8);
        Expect(AreInHand(PlayerBody), $"{definition.Id}: il tasto non estrae le armi");
        Pass(parameters.SheatheAfterSeconds * 3);
        Expect(AreInHand(PlayerBody), $"{definition.Id}: estratte col tasto, si ripongono da sole");
        Press();
        Pass(0.8);
        Expect(AreStowed(PlayerBody), $"{definition.Id}: il tasto non ripone le armi");

        // Un colpo vero: la spada è fuori quando la lama arriva, e lo scudo subito dopo. Chi non colpisce ancora con la sua arma la lascia lì.
        // Chi tira (SNZ-20) premendo non colpisce: il tiro parte rilasciando, e lo prova ShotCheck.
        var animator = Play.Player.Animator.Motion!;
        if (definition.BasicAttack is { } attack && Content.Abilities.Get(attack).Targeting.Projectile is not null)
        {
            Expect(combat.Attack() is null && AreStowed(PlayerBody), $"{definition.Id}: premendo l'attacco il tiro parte subito, o l'arma esce");
        }
        else
        {
            Expect(combat.Attack() is { IsSuccess: true }, $"{definition.Id}: il colpo non parte ad arma riposta");
            var contact = animator.SecondsToContact ?? 0f;
            Pass(contact);
            Expect(definition.ShowsWeapon ? PlayerBody.Outfit!.Weapons[0].IsOnHand : AreStowed(PlayerBody), $"{definition.Id}: colpendo, l'arma non è {(definition.ShowsWeapon ? "in mano quando arriva" : "riposta")}");
            Pass(1.2);
            Expect(AreInHand(PlayerBody) == definition.ShowsWeapon, $"{definition.Id}: dopo il colpo l'arma si ripone subito");
        }

        Pass(parameters.SheatheAfterSeconds + 0.1);
        Expect(AreStowed(PlayerBody), $"{definition.Id}: {parameters.SheatheAfterSeconds} s dopo il colpo l'arma non è riposta");
        combat.Targeted();
        Pass(0.8);
        Expect(AreInHand(PlayerBody) == definition.ShowsWeapon, $"{definition.Id}: preso di mira, l'arma è in mano: {!definition.ShowsWeapon}");
        Pass(parameters.SheatheAfterSeconds + 0.1);

        // Un colpo subito passa dai fatti della partita.
        if (combat.Combatant is { } combatant)
        {
            _main.Simulation!.Events.Publish(new CombatantDamaged(combatant.Id, combatant.Id, 1, combatant.Health.Current));
            Pass(0.8);
            Expect(AreInHand(PlayerBody) == definition.ShowsWeapon, $"{definition.Id}: colpito, l'arma è in mano: {!definition.ShowsWeapon}");
            Pass(parameters.SheatheAfterSeconds + 0.1);
        }

        // In scivolata e da morto ciò che pende non finisce nel pavimento.
        var motion = Play.Player.Animator;
        var lowest = float.PositiveInfinity;
        foreach (var isDead in new[] { false, true })
        {
            (motion.IsLow, motion.IsSliding, motion.IsDead) = (!isDead, !isDead, isDead);
            for (var frame = 0; frame < 90; frame++)
            {
                motion._Process(1.0 / 60);
                foreach (var piece in PlayerBody.FindChildren("*", nameof(Node3D), true, false).OfType<HangingPiece>())
                {
                    piece._Process(1.0 / 60);
                    var skeleton = PlayerBody.GetNode<Skeleton3D>("Model/Skeleton3D");
                    var tip = skeleton.GetBoneGlobalPose(skeleton.FindBone(piece.GetParent<BoneAttachment3D>().BoneName)) * piece.Transform * piece.Tip;
                    lowest = Math.Min(lowest, tip.Y * 16f);
                }
            }
        }

        (motion.IsLow, motion.IsSliding, motion.IsDead) = (false, false, false);
        GD.Print($"[test-game] {definition.Id}: la punta di ciò che pende scende al più a {lowest:0.0} unità dal pavimento");
        Expect(lowest > -0.1f, $"{definition.Id}: in scivolata o da morto ciò che pende entra nel pavimento di {-lowest:0.0} unità");
        Pass(0.5);
        await Frames(2);
    }

    private TestPlay Play => _main.World.GetChild<TestPlay>(0);

    private ModularRig PlayerBody => Play.Player.GetNode<ModularRig>("Body");

    private void IsWorn(ClassDef definition, string when) =>
        Expect(PlayerBody.Outfit?.Class == definition.Id && Pieces(PlayerBody).Count > 0 && AreStowed(PlayerBody),
            $"{when}, {definition.Id} ha addosso {PlayerBody.Outfit?.Class} con {Pieces(PlayerBody).Count} pezzi, armi riposte {AreStowed(PlayerBody)}");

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

    private void TheWornPiecesAreSeen()
    {
        var body = Body();
        var seen = 0;
        foreach (var definition in Content.Classes.All)
        {
            Wardrobe.Outfits.Wear(body, definition.Id.Value);
            var classOnly = Pieces(body);
            foreach (var item in Content.Items.All.Where(item => item.Wear.Count > 0))
            {
                var expected = item.Wear.Select(piece => (piece.Socket, Path: $"res://asset/modelli/{piece.Model}.bbmodel"))
                    .Where(piece => body.Mounted(piece.Socket)?.SceneFilePath != piece.Path)
                    .Select(piece => $"{piece.Socket}={piece.Path}").Order().ToList();
                Wardrobe.Pieces.Show(body, [item.Id.Value]);
                var added = Pieces(body);
                foreach (var already in classOnly)
                {
                    added.Remove(already);
                }

                seen += added.Count;
                Expect(added.SequenceEqual(expected), $"{definition.Id} con {item.Id}: in più ha {string.Join(", ", added)}, i dati dicono {string.Join(", ", expected)}");
                var meshes = body.FindChildren("socket_*", nameof(Marker3D), true, false).SelectMany(socket => socket.GetChildren())
                    .Where(piece => expected.Any(text => text.EndsWith(piece.SceneFilePath, StringComparison.Ordinal)))
                    .SelectMany(piece => piece.FindChildren("*", nameof(MeshInstance3D), true, false)).Cast<MeshInstance3D>().ToList();
                Expect(meshes.All(mesh => mesh.GetActiveMaterial(0) == mesh.Mesh.SurfaceGetMaterial(0)), $"{definition.Id} con {item.Id}: i pezzi non hanno i colori del loro modello");
            }

            Wardrobe.Pieces.Show(body, []);
            Expect(Pieces(body).SequenceEqual(classOnly), $"{definition.Id}: tolto tutto restano {string.Join(", ", Pieces(body))}");
            Wardrobe.Pieces.Show(body, ["un oggetto che non c'è"]);
            Expect(Pieces(body).SequenceEqual(classOnly), $"{definition.Id}: un oggetto che non c'è mette {string.Join(", ", Pieces(body))}");
        }

        Expect(seen > 0, "nessun pezzo indossato si vede addosso a nessuna classe");
        body.Free();
    }

    // SNZ-392: un'arma col suo held dà il suo aspetto all'arma in mano della classe che la può indossare, e tolta torna quella della classe.
    private void TheHeldWeaponIsSeen()
    {
        var body = Body();
        var seen = 0;
        foreach (var definition in Content.Classes.All)
        {
            Wardrobe.Outfits.Wear(body, definition.Id.Value);
            if (body.Outfit is not { } outfit || outfit.Weapons.FirstOrDefault(weapon => weapon.Path.HandBone.StartsWith("hand_", StringComparison.Ordinal)) is not { } weapon)
            {
                continue;
            }

            var own = Looks(weapon.Piece);
            foreach (var item in Content.Items.All.Where(item => item.Held is not null && (item.ClassTags.Count == 0 || item.ClassTags.Any(definition.Tags.Contains))))
            {
                var scene = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{item.Held}.tscn");
                var expected = Looks(scene);
                scene.Free();
                Wardrobe.Pieces.Show(body, [item.Id.Value]);
                var shown = Looks(weapon.Piece);
                Expect(shown.SequenceEqual(expected), $"{definition.Id} con {item.Id}: in mano {string.Join(", ", shown)}, la scena {item.Held} dice {string.Join(", ", expected)}");
                Expect(weapon.Piece.FindChildren("*", nameof(GeometryInstance3D), true, false).Cast<GeometryInstance3D>().All(outfit.Shapes.Contains),
                    $"{definition.Id} con {item.Id}: le forme nuove dell'arma non sono fra quelle della classe (lampo, sfumatura)");
                seen++;
                Wardrobe.Pieces.Show(body, []);
                Expect(Looks(weapon.Piece).SequenceEqual(own), $"{definition.Id} senza {item.Id}: in mano {string.Join(", ", Looks(weapon.Piece))}, la classe dice {string.Join(", ", own)}");
            }
        }

        Expect(seen > 0, "nessuna arma col suo held si vede in mano a nessuna classe");
        GD.Print($"[test-game] armi in mano: {seen} viste al posto di quella della classe, e tornate");
        body.Free();
    }

    // Che cosa c'è sotto un'arma: i figli coi loro nomi e le scene che istanziano.
    private static List<string> Looks(Node node) => [.. node.GetChildren().Select(child => $"{child.Name}={child.SceneFilePath}")];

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

    private static List<BoneAttachment3D> Mounts(ModularRig body) =>
        [.. body.GetNode("Model/Skeleton3D").GetChildren().OfType<BoneAttachment3D>().Where(mount => mount.Name.ToString().StartsWith(ClassOutfits.MountPrefix, StringComparison.Ordinal))];

    // Ogni arma una volta sola, e tutte dalla stessa parte.
    private static bool AreStowed(ModularRig body) => AreAll(body, drawn: false);

    private static bool AreInHand(ModularRig body) => AreAll(body, drawn: true);

    private static bool AreAll(ModularRig body, bool drawn) => body.Outfit is { Weapons.Count: > 0 } outfit && outfit.Weapons.All(weapon =>
        weapon.Piece.GetParent() == (drawn ? weapon.Hand : weapon.Stow) && weapon.Piece.Transform.IsEqualApprox(drawn ? weapon.InHand : weapon.Stowed)
        && body.FindChildren("*", nameof(Node3D), true, false).Count(node => node.SceneFilePath == weapon.Piece.SceneFilePath) == 1);

    // Mentre vanno da un posto all'altro, ognuna per conto suo: c'è una volta, e se è ferma è in mano o al suo posto.
    private static bool AreOnTheWay(ModularRig body) => body.Outfit is { Weapons.Count: > 0 } outfit && outfit.Weapons.All(weapon =>
        (weapon.Piece.GetParent() == weapon.Hand || weapon.Piece.GetParent() == weapon.Stow)
        && (weapon.IsTravelling || weapon.Piece.Transform.IsEqualApprox(weapon.IsOnHand ? weapon.InHand : weapon.Stowed))
        && body.FindChildren("*", nameof(Node3D), true, false).Count(node => node.SceneFilePath == weapon.Piece.SceneFilePath) == 1);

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
