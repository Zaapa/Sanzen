using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 delle facce (SNZ-147), coi dati e i modelli veri: ogni espressione mette sulle ossa le pose del suo modello, per ogni
/// forma degli occhi; lo sguardo va dalla parte giusta; i colori sono quelli scelti; un <c>AnimationPlayer</c> le comanda; chi non ha
/// la faccia non dà errori; mercanti e goblin hanno la loro (SNZ-150). In partita: le azioni (SNZ-152), il colpo, la morte, i tasti di prova, quanto costano quattro facce e che da lontano si fermano.
/// </summary>
public sealed class FaceCheck
{
    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private const int Faces = 4;
    private const int Frames = 20000;

    private readonly List<string> _failures = [];
    private readonly Node _host;
    private Main _main = null!;

    private FaceCheck(Node host) => _host = host;

    private Wardrobe Wardrobe => _main.Wardrobe!;

    private ContentDb Content => Wardrobe.Content;

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private CharacterFace Own => CharacterFace.Of(Play.Player)!;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return [$"facce: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var check = new FaceCheck(host) { _main = mainScene.Instantiate<Main>() };
        check._main.DebugCommandsOverride = true;
        host.AddChild(check._main);
        try
        {
            await check.NextFrame();
            check.EveryExpression_PosesTheBones_OfEveryModel();
            check.TheColors_AreTheChosenOnes();
            check.WithoutAFace_NothingHappens();
            check.MerchantsAndGoblins_MoveTheirFace();
            await check.AnAnimation_SaysWhatToShow();
            await check.InTheGame();
        }
        finally
        {
            host.RemoveChild(check._main);
            check._main.Free();
            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }

        return check._failures;
    }

    // Le pose attese vengono dall'AnimationPlayer del modello, non da chi le mette in gioco.
    private void EveryExpression_PosesTheBones_OfEveryModel()
    {
        var body = AddBody(Appearances.Starting(Content));
        var face = CharacterFace.Of(body)!;
        foreach (var eyes in Content.Eyes.All)
        {
            Wardrobe.Dress(body, body.Look! with { Eyes = eyes.Id });
            var module = body.Mounted(Wardrobe.FaceSocket);
            if (module?.SceneFilePath.GetFile() != $"{eyes.Model}.bbmodel")
            {
                _failures.Add($"facce: con {eyes.Id} il modulo è «{module?.SceneFilePath}»");
                continue;
            }

            var skeleton = module.GetNode<Skeleton3D>("Skeleton3D");
            var reference = GameScenes.Instantiate<Node3D>(module.SceneFilePath);
            _host.AddChild(reference);
            var (player, expected) = (reference.GetNode<AnimationPlayer>("AnimationPlayer"), reference.GetNode<Skeleton3D>("Skeleton3D"));
            foreach (var expression in Content.Expressions.All)
            {
                face.ShowExpression(expression.Id.Value, 0, FaceLook.Ahead);

                // Due passi: il primo fa partire le sopracciglia, il secondo le porta in fondo, prima di un battito.
                face._Process(0.001);
                face._Process(Content.Parameters.Face.BrowSeconds);
                var eyesPose = face.Motion!.Eyes;
                foreach (var pose in new[] { $"brows_{expression.Brows}", $"eyes_{eyesPose}", $"mouth_{expression.Mouth}" })
                {
                    player.Play(pose);
                    player.Seek(0, update: true);
                }

                var wrong = Enumerable.Range(0, skeleton.GetBoneCount()).Where(bone =>
                    skeleton.GetBonePosePosition(bone).DistanceTo(expected.GetBonePosePosition(bone)) > 0.0005f
                    || Mathf.Abs(skeleton.GetBonePoseRotation(bone).Dot(expected.GetBonePoseRotation(bone))) < 0.9999f).Select(skeleton.GetBoneName).ToList();
                Expect(wrong.Count == 0, $"{eyes.Id}, {expression.Id}: fuori posto {string.Join(", ", wrong.Take(5))}");
            }

            face.ShowExpression("neutral", 0, FaceLook.Ahead);
            face._Process(0.001);
            var (left, right) = (skeleton.FindBone("pupil_l"), skeleton.FindBone("pupil_r"));
            var ahead = skeleton.GetBonePosePosition(right).X;
            face.ShowExpression("neutral", 0, FaceLook.Right);
            face._Process(0.001);
            var moved = skeleton.GetBonePosePosition(right).X - ahead;

            // Il corpo guarda verso −Z: la sua destra è +X.
            Expect(skeleton.GetBoneGlobalPose(right).Origin.X > skeleton.GetBoneGlobalPose(left).Origin.X && Mathf.IsEqualApprox(moved, 0.03125f), $"{eyes.Id}: guardando a destra la pupilla destra si sposta di {moved}");
            _host.RemoveChild(reference);
            reference.Free();
        }

        Remove(body);
    }

    private void TheColors_AreTheChosenOnes()
    {
        var look = Appearances.Starting(Content) with { Skin = new("skin_dark"), HairDye = new("hair_blond"), EyesDye = new("eyes_violet") };
        var (one, two) = (AddBody(look), AddBody(look));
        var colors = ColorsOf(MaterialOf(one));
        var original = ColorsOf((StandardMaterial3D)one.Mounted(Wardrobe.FaceSocket)!.GetNode<MeshInstance3D>("Skeleton3D/Mesh").Mesh.SurfaceGetMaterial(0));
        foreach (var (key, tone) in FaceTints.Of(Content, look).Where(color => original.Contains(color.Key)))
        {
            Expect(colors.Contains(tone), $"nella faccia non c'è {tone} al posto di {key}");
        }

        Expect(!colors.Contains("#4a9bd0") && !colors.Contains("#d29e8e"), "nella faccia restano i colori del modello");
        Expect(MaterialOf(one) == MaterialOf(two), "due facce uguali non dividono il materiale");

        // Entrando nella scena il corpo si ritinge: la faccia no. E cambiando solo i vestiti resta quella.
        var module = one.Mounted(Wardrobe.FaceSocket);
        one.Assemble();
        Wardrobe.Dress(one, look with { TopDye = new("cloth_red") });
        Expect(one.Mounted(Wardrobe.FaceSocket) == module && ColorsOf(MaterialOf(one)).SetEquals(colors), "ritinto il corpo, la faccia cambia");
        Remove(one);
        Remove(two);
    }

    // Un corpo col nodo ma senza socket, uno senza il nodo, e un nemico che non ha un corpo così.
    private void WithoutAFace_NothingHappens()
    {
        var nobody = new ModularRig();
        nobody.AddChild(new Node3D { Name = "Model" });
        var face = new CharacterFace { Name = CharacterFace.NodeName };
        nobody.AddChild(face);
        _host.AddChild(nobody);
        Wardrobe.GiveFace(nobody, Appearances.Starting(Content));
        face.Expression = "happy";
        face.IsDead = true;
        face.Talk(1);
        face.Hurt();
        face._Process(0.1);
        Expect(!face.ShowExpression("angry", 1, FaceLook.Left) && face.Motion is null && face.Actions is null, "senza il socket c'è una faccia");
        Remove(nobody);

        var noNode = GameScenes.Instantiate<ModularRig>("res://test/rig_campione.tscn");
        _host.AddChild(noNode);
        Wardrobe.GiveFace(noNode, Appearances.Starting(Content));
        Expect(CharacterFace.Of(noNode) is null && noNode.Mounted(Wardrobe.FaceSocket) is null, "senza il nodo c'è una faccia");
        Remove(noNode);
    }

    // SNZ-150: i mercanti, fatti come in città, e i goblin, dalla loro scena, muovono il loro modulo come il personaggio: ogni espressione
    // mette sulle ossa le pose del modulo, comprese sopracciglia e baffi, che cambiano con l'espressione. In partita i goblin non ci sono
    // ancora: la loro faccia la accende qui WearOwn, come farà chi li mette in gioco.
    private void MerchantsAndGoblins_MoveTheirFace()
    {
        var merchants = new MerchantInteraction(Content);
        var marker = new LevelMarker(LevelMarkerKind.Merchant, 0, 0, 0, null, 1, null, 0);
        List<Node3D> figures = [
            .. Content.Merchants.All.Select(merchant => merchants.Create(marker with { Id = merchant.Id.Value })),
            .. new[] { "goblin", "goblin_veteran" }.Select(visual => GameScenes.Instantiate<Node3D>($"res://scenes/visual/{visual}.tscn")),
        ];
        foreach (var figure in figures)
        {
            _host.AddChild(figure);
            figure.AddChild(new Camera3D { Position = new Vector3(0f, 1.2f, -2f), Current = true });
            var rig = figure as ModularRig ?? figure.GetNode($"Merchant/{MerchantInteraction.BodyNode}").GetChild<ModularRig>(0);
            var who = rig.SceneFilePath.GetFile();
            if (figure == rig)
            {
                CharacterFace.Of(rig)?.WearOwn(Content);
            }

            if (CharacterFace.Of(rig) is not { Motion: not null } face || rig.Mounted(Wardrobe.FaceSocket) is not { } module)
            {
                _failures.Add($"facce: {who} non muove una faccia");
                Remove(figure);
                continue;
            }

            Expect(!FacePoses.Read(GD.Load<PackedScene>(module.SceneFilePath))!.Missing(Content).Any(), $"{who}: al modulo mancano pose");
            var skeleton = module.GetNode<Skeleton3D>("Skeleton3D");
            var reference = GameScenes.Instantiate<Node3D>(module.SceneFilePath);
            _host.AddChild(reference);
            var (player, expected) = (reference.GetNode<AnimationPlayer>("AnimationPlayer"), reference.GetNode<Skeleton3D>("Skeleton3D"));
            var moved = new Dictionary<string, HashSet<string>>();
            foreach (var expression in Content.Expressions.All)
            {
                face.ShowExpression(expression.Id.Value, 0, FaceLook.Ahead);
                face._Process(0.001);
                face._Process(Content.Parameters.Face.BrowSeconds);
                foreach (var pose in new[] { $"brows_{expression.Brows}", $"eyes_{face.Motion.Eyes}", $"mouth_{expression.Mouth}" })
                {
                    player.Play(pose);
                    player.Seek(0, update: true);
                }

                var wrong = Enumerable.Range(0, skeleton.GetBoneCount()).Where(bone =>
                    skeleton.GetBonePosePosition(bone).DistanceTo(expected.GetBonePosePosition(bone)) > 0.0005f
                    || Mathf.Abs(skeleton.GetBonePoseRotation(bone).Dot(expected.GetBonePoseRotation(bone))) < 0.9999f).Select(skeleton.GetBoneName).ToList();
                Expect(wrong.Count == 0, $"{who}, {expression.Id}: fuori posto {string.Join(", ", wrong.Take(5))}");
                foreach (var bone in new[] { "brow_l", "mustache_l" }.Where(bone => skeleton.FindBone(bone) >= 0))
                {
                    var index = skeleton.FindBone(bone);
                    moved.TryAdd(bone, []);
                    moved[bone].Add($"{skeleton.GetBonePosePosition(index)} {skeleton.GetBonePoseRotation(index)}");
                }
            }

            // Il veterano non ha sopracciglia, e i baffi li ha solo il fabbro.
            var bones = who switch { "blacksmith.tscn" => 2, "goblin_veteran.tscn" => 0, _ => 1 };
            Expect(moved.Count == bones && moved.Values.All(places => places.Count >= 4), $"{who}: sopracciglia e baffi non seguono l'espressione ({string.Join(", ", moved.Select(bone => $"{bone.Key} {bone.Value.Count}"))})");
            Remove(reference);
            Remove(figure);
        }
    }

    private async Task AnAnimation_SaysWhatToShow()
    {
        var body = AddBody(Appearances.Starting(Content));
        var face = CharacterFace.Of(body)!;
        var animation = new Animation { Length = 1f };
        var method = animation.AddTrack(Animation.TrackType.Method);
        animation.TrackSetPath(method, CharacterFace.NodeName);
        animation.TrackInsertKey(method, 0.1, new Godot.Collections.Dictionary
        {
            ["method"] = nameof(CharacterFace.ShowExpression),
            ["args"] = new Godot.Collections.Array { "angry", 0.3, (int)FaceLook.Left },
        });
        animation.TrackInsertKey(method, 0.15, new Godot.Collections.Dictionary { ["method"] = nameof(CharacterFace.Talk), ["args"] = new Godot.Collections.Array { 0.2 } });
        var property = animation.AddTrack(Animation.TrackType.Value);
        animation.TrackSetPath(property, $"{CharacterFace.NodeName}:{nameof(CharacterFace.Expression)}");
        animation.ValueTrackSetUpdateMode(property, Animation.UpdateMode.Discrete);
        animation.TrackInsertKey(property, 0, "sad");
        animation.TrackInsertKey(property, 0.8, "happy");
        var library = new AnimationLibrary();
        library.AddAnimation("scena", animation);
        var player = new AnimationPlayer();
        body.AddChild(player);
        player.AddAnimationLibrary(string.Empty, library);
        player.Play("scena");
        var seen = new List<string>();
        var (talked, lookedLeft) = (false, false);
        var until = Time.GetTicksMsec() + 5000;
        while ((player.IsPlaying() || seen.Count == 0) && Time.GetTicksMsec() < until)
        {
            await NextFrame();
            var shown = face.Motion!.Shown.Id.Value;
            if (seen.LastOrDefault() != shown)
            {
                seen.Add(shown);
            }

            talked |= face.Motion.IsTalking;
            lookedLeft |= shown == "angry" && face.Motion.Look == FaceLook.Left;
        }

        Expect(seen.SequenceEqual(["sad", "angry", "sad", "happy"]) && talked && lookedLeft, $"da un'animazione si vede {string.Join(", ", seen)}; parla {talked}, guarda a sinistra {lookedLeft}");
        Remove(body);
    }

    private async Task InTheGame()
    {
        Open();
        var samples = Play.Camera.GetNodeOrNull("Samples")?.GetChildren().OfType<ModularRig>().Where(sample => sample.SceneFilePath != BossPreview.FigureScene).ToList() ?? [];
        Expect(samples.Count >= 2 && samples.All(sample => sample.Mounted(Wardrobe.FaceSocket) is not null), $"sotto «Caricamento…» non si prepara la faccia ({samples.Count} corpi)");
        await Seconds(0.5);
        Expect(Own.Motion is not null && Play.Player.GetNode<ModularRig>("Body").Mounted(Wardrobe.FaceSocket) is { } module && module.IsVisibleInTree(), "in partita il personaggio non ha la faccia");

        await TheActions_ChangeTheFace();

        // I tasti di prova: tutte le espressioni, e poi si parla guardando di lato.
        var seen = new HashSet<string>();
        for (var press = 0; press < Content.Expressions.All.Count; press++)
        {
            Push(TestPlay.ExpressionKey);
            seen.Add(Own.Motion!.Shown.Id.Value);
        }

        Push(TestPlay.TalkKey);
        Expect(seen.Count == Content.Expressions.All.Count && Own.Motion!.IsTalking && Own.Motion.Look == FaceLook.Left, $"coi tasti di prova si vedono {seen.Count} espressioni su {Content.Expressions.All.Count}, parla {Own.Motion!.IsTalking}");
        Own.ShowExpression("happy", 0, FaceLook.Ahead);

        Play.DummyHitsPlayer();
        Expect(Own.Motion.Shown.Id == FaceMotion.Pain, $"colpito, la faccia è {Own.Motion.Shown.Id}");
        await Seconds(Content.Parameters.Face.HurtSeconds + 0.2);
        Expect(Own.Motion.Shown.Id.Value == "happy", $"passato il dolore, la faccia è {Own.Motion.Shown.Id}");
        var health = Play.PlayerCombat.Combatant!.Health;
        health.Lose(health.Current);
        await Seconds(0.2);
        Expect(Own.Motion.Eyes == FaceMotion.ClosedEyes && Own.IsDead, $"da morto gli occhi sono {Own.Motion.Eyes}");
        health.Show(health.Max);
        await Seconds(0.2);
        Expect(Own.Motion.Shown.Id.Value == "happy", $"rialzato, la faccia è {Own.Motion.Shown.Id}");

        FourFaces_CostLittle_AndStopFarAway();
    }

    // SNZ-152, coi comandi veri e i dati del gioco: ogni azione fa la sua faccia, poi torna quella di prima.
    private async Task TheActions_ChangeTheFace()
    {
        var (player, life, seen) = (Play.Player, Play.PlayerCombat.Combatant!.Health, new List<string>());
        var meadow = new Vector3(180f, 0f, 100f);
        TestFloor.Add(Play, meadow);
        player.PutBack(meadow + (Vector3.Back * 18f));
        void See()
        {
            if (Own.Motion!.Shown.Id.Value is var shown && seen.LastOrDefault() != shown)
            {
                seen.Add(shown);
            }
        }

        _host.GetTree().ProcessFrame += See;
        await Expecting("fermo", 0.5, []);
        await Expecting("camminando e correndo", 0.1, [], async () =>
        {
            Input.ActionPress("move_up");
            await Seconds(0.6);
            Input.ActionPress("run");
            await Seconds(0.6);
        });
        await Expecting("saltando di corsa", 1.5, ["determined"], () => Tap("jump"));
        Input.ActionRelease("run");
        player.PutBack(meadow);
        await Seconds(0.8);
        await Expecting("saltando al passo", 1.2, [], () => Tap("jump"));
        Input.ActionRelease("move_up");
        await Expecting("scattando", 1.5, ["determined"], () => Tap("dash"));
        var strikes = 0;
        await Expecting("con colpi di fila", 1.6, ["angry"], async () =>
        {
            for (var turn = 0; turn < 20; turn++)
            {
                strikes += Play.PlayerCombat.Attack() is { IsSuccess: true } ? 1 : 0;
                await Seconds(0.1);
            }
        });
        Expect(strikes >= 3, $"in due secondi i colpi sono {strikes}");
        await Expecting("cadendo da 5 m", 2.2, ["scared"], () =>
        {
            player.PutBack(meadow + (Vector3.Up * 5f));
            return Task.CompletedTask;
        });
        await Expecting("con poca vita e poi curato", 3, ["tired", "disgusted", "happy"], async () =>
        {
            life.Lose(life.Max * 4 / 5);
            await Seconds(0.5);
            life.Restore(life.Max);
        });
        await Expecting("raccogliendo", 1.8, ["happy"], () =>
        {
            var match = Play.GetNode<MatchSync>("Match");
            match.Items!.PickUp(match.SpawnEntity(GroundItem.Kind, player.GlobalPosition, 0f, true, CharacterWire.PileToText(new ItemPile(Guid.NewGuid(), Content.Items.All[0].Id, 1))));
            return Task.CompletedTask;
        });

        // Chi parla in un dialogo tiene la faccia che gli hanno chiesto.
        await Expecting("colpendo mentre un dialogo chiede una faccia", 2.5, ["sad"], () =>
        {
            Own.ShowExpression("sad", 2, FaceLook.Ahead);
            Play.PlayerCombat.Attack();
            return Task.CompletedTask;
        });
        _host.GetTree().ProcessFrame -= See;

        async Task Expecting(string what, double seconds, string[] faces, Func<Task>? act = null)
        {
            seen.Clear();
            See();
            if (act is not null)
            {
                await act();
            }

            await Seconds(seconds);
            Expect(seen.SequenceEqual([.. faces.Prepend("neutral"), .. faces.Length > 0 ? ["neutral"] : Array.Empty<string>()]), $"{what}, le facce sono {string.Join(", ", seen)}");
        }

        async Task Tap(string action)
        {
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
            await Seconds(0.1);
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        }
    }

    private void FourFaces_CostLittle_AndStopFarAway()
    {
        var bodies = Enumerable.Range(0, Faces).Select(index =>
        {
            var body = GameScenes.Instantiate<ModularRig>(BodyScene);
            Wardrobe.Dress(body, Appearances.Random(Content, new Random(index).Next));
            Play.AddChild(body);
            body.GlobalPosition = Play.Camera.GlobalPosition + new Vector3(index, -1f, 3f);
            return body;
        }).ToList();
        var faces = bodies.Select(body => CharacterFace.Of(body)!).ToList();
        foreach (var face in faces)
        {
            face.Talk(1000000);
        }

        // Tutte parlano e battono le ciglia, il caso peggiore; il migliore di alcuni giri, perché nei primi alloca il runtime.
        var (least, fastest) = (long.MaxValue, double.MaxValue);
        for (var round = 0; round < 5; round++)
        {
            var watch = Stopwatch.GetTimestamp();
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < Frames; frame++)
            {
                for (var index = 0; index < faces.Count; index++)
                {
                    faces[index].Actions!.Attack();
                    faces[index].Actions!.Body(isDashing: frame % 40 < 20, isAirborne: frame % 200 > 100, -frame % 200);
                    faces[index].Actions!.Life(frame % 100, 100);
                    faces[index]._Process(1.0 / 60);
                }
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            fastest = Math.Min(fastest, Stopwatch.GetElapsedTime(watch).TotalMicroseconds / Frames);
        }

        GD.Print(string.Create(CultureInfo.InvariantCulture, $"[test-game] facce: {Faces} che parlano costano {fastest:0.0} µs e {(double)least / Frames:0.000} byte a fotogramma"));
        Expect(least == 0, $"{Frames} fotogrammi di {Faces} facce allocano {least} byte");
        Expect(fastest < 200, $"{Faces} facce costano {fastest} µs a fotogramma");

        // Oltre la distanza le ossa restano ferme; tornando vicino la faccia è quella di adesso.
        var (far, distance) = (bodies[0], (float)Content.Parameters.Face.VisibleDistance);
        far.GlobalPosition = Play.Camera.GlobalPosition + new Vector3(0f, 0f, distance + 3f);
        var skeleton = far.Mounted(Wardrobe.FaceSocket)!.GetNode<Skeleton3D>("Skeleton3D");
        faces[0].Talk(0);
        faces[0]._Process(10);
        faces[0].ShowExpression("surprised", 0, FaceLook.Ahead);
        var still = Positions(skeleton);
        faces[0]._Process(0.2);
        var stillThere = Positions(skeleton).SequenceEqual(still);
        far.GlobalPosition = Play.Camera.GlobalPosition + new Vector3(0f, 0f, distance - 3f);
        faces[0]._Process(0.01);
        Expect(stillThere && !Positions(skeleton).SequenceEqual(still), $"oltre {distance} m la faccia sta ferma {stillThere}, e più vicino si muove {!Positions(skeleton).SequenceEqual(still)}");
        bodies.ForEach(Remove);
    }

    private void Open()
    {
        var content = _main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova",
            content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, Main.BaseCampStart);
        var campaignId = Guid.NewGuid();
        store.Save(CharacterCreation.Add(store.Create(campaignId, "Prova facce", "test", DateTimeOffset.Now).Value, content, character).Value, DateTimeOffset.Now);
        _main.ContinueCampaign(campaignId);
    }

    private ModularRig AddBody(CharacterAppearance look)
    {
        var body = GameScenes.Instantiate<ModularRig>(BodyScene);
        Wardrobe.Dress(body, look);
        _host.AddChild(body);

        // Fuori dalla partita può non esserci una camera, e senza chi guarda la faccia sta ferma.
        body.AddChild(new Camera3D { Position = new Vector3(0f, 1.6f, -2f), Current = true });
        return body;
    }

    private static List<Vector3> Positions(Skeleton3D skeleton) => [.. Enumerable.Range(0, skeleton.GetBoneCount()).Select(skeleton.GetBonePosePosition)];

    private static StandardMaterial3D MaterialOf(ModularRig body) =>
        (StandardMaterial3D)body.Mounted(Wardrobe.FaceSocket)!.GetNode<MeshInstance3D>("Skeleton3D/Mesh").GetSurfaceOverrideMaterial(0);

    private static HashSet<string> ColorsOf(StandardMaterial3D material)
    {
        using var image = material.AlbedoTexture.GetImage();
        return [.. from y in Enumerable.Range(0, image.GetHeight())
                   from x in Enumerable.Range(0, image.GetWidth())
                   let color = image.GetPixel(x, y)
                   where color.A > 0f
                   select $"#{color.ToHtml(false)}"];
    }

    private static void Remove(Node node)
    {
        node.GetParent().RemoveChild(node);
        node.Free();
    }

    private void Push(Key key)
    {
        _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private async Task NextFrame() => await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);

    private async Task Seconds(double seconds) => await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add(string.Create(CultureInfo.InvariantCulture, $"facce: {failure}"));
        }
    }
}
