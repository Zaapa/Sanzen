using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del collaudo della città (SNZ-30), scritto dal tester e lanciato da strumenti/test-citta: ciò che InteractionCheck non fa, col personaggio che cammina
/// davvero (input simulato). Nella città vera: il portale in fondo alla strada a nord e lo spazio dell'orologio senza niente che
/// ferma; chi arriva sta in piedi; contro il passaggio a sud, camminando, correndo, scivolando e in diagonale, nessuno esce dal
/// bordo né cade; il mercante non si sposta né si attraversa quando gli si cammina addosso, e un colpo non gli fa niente; la
/// portata dell'invito, il suo bordo e l'invito che non passa dai muri; con due mercanti a portata sceglie quello al centro dello
/// schermo; il tasto E e il pulsante X del controller lo usano una volta sola anche tenuti premuti, e senza invito niente; i
/// colpi accanto ai barili della bottega del fabbro non li rompono.
/// </summary>
public static class TownCheck
{
    private const string Town = "citta";
    private const int PhysicsFramesPerSecond = 60;

    // Il corpo del personaggio, che i controlli dei posti liberi non contano.
    private static Rid _ignored;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        var catalog = GameComposition.Interactions(content);
        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = levels;
        play.Interactions = catalog;
        host.AddChild(play);
        _ignored = play.Player.GetRid();
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            trial.Go(Town);
            await Frames(host, 3);
            failures.AddRange(await ThePlaces(host, play, trial));
            failures.AddRange(await TheWestEdge(host, play, trial));
            failures.AddRange(await TheMerchantModels(host, Merchants(trial)));
            failures.AddRange(await TheMerchantsStand(host, play, trial));
            failures.AddRange(TheShopkeepersFaceTheCounter(trial));
            failures.AddRange(await TheReach(host, play, trial));
            failures.AddRange(await TwoMerchantsInReach(host, play, trial));
            failures.AddRange(await TheKeys(host, play, trial));
            failures.AddRange(await BarrelsDoNotBreak(host, play, trial));
        }
        finally
        {
            ReleaseAll();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    // Il portale del dungeon sull'altare, in cima (SNZ-363), lo spazio dell'orologio libero sulla piazza, e chi arriva sta in piedi.
    private static async Task<List<string>> ThePlaces(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var plan = trial.Level!.Plan;
        var corner = trial.Shown!.Position;
        var portals = plan.Pieces.Where(placed => placed.Piece.Id.Value == "portale").ToList();
        if (portals.Count != 1 || Math.Abs(portals[0].X - 60f) > 0.01f || Math.Abs(portals[0].Y - 27f) > 0.01f || Math.Abs(portals[0].Z - 28.7f) > 0.01f)
        {
            failures.Add($"città: il portale non è uno solo in 60 27 28.7 ({string.Join("; ", portals.Select(p => $"{p.X} {p.Y} {p.Z}"))})");
        }

        if (!plan.Level.Markers.Any(marker => marker.Kind == LevelMarkerKind.Portal && marker.X == 60 && marker.Layer == 28 && marker.Z == 31))
        {
            failures.Add("città: manca il marcatore portale 60 28 31");
        }

        var space = play.GetWorld3D().DirectSpaceState;
        using var box = new BoxShape3D { Size = new Vector3(3.9f, 2.9f, 3.9f) };
        using var clock = new PhysicsShapeQueryParameters3D
        {
            Shape = box,
            Transform = new Transform3D(Basis.Identity, corner + new Vector3(36f, 17.55f, 82f)),
            CollisionMask = uint.MaxValue,
        };
        var inClock = space.IntersectShape(clock, 8);
        if (inClock.Count > 0)
        {
            failures.Add($"città: nello spazio dell'orologio (x 34-38, z 80-84) c'è qualcosa che ferma ({inClock.Count} corpi)");
        }

        if (plan.Pieces.Any(placed => placed.Y >= 9.95f && placed.X > 34f && placed.X < 38f && placed.Z > 80f && placed.Z < 84f && placed.Piece.BlocksWalk))
        {
            failures.Add("città: nello spazio dell'orologio c'è un pezzo che ferma");
        }

        // Chi arriva sta in piedi al punto d'inizio, e da fermo non scivola né cade.
        await PutPlayer(host, play, trial.Arrival!.Value);
        await PhysicsFrames(host, PhysicsFramesPerSecond);
        var at = play.Player.GlobalPosition - corner;
        if (Math.Abs(at.Y) > 0.1f || new Vector2(at.X - 79.5f, at.Z - 107.5f).Length() > 0.2f)
        {
            failures.Add($"città: chi arriva non sta in piedi al punto d'inizio 79 1 107, in fondo valle ({at})");
        }

        // Dalla grotta dell'altare, correndo verso nord, ci si ferma contro il portale (SNZ-363: in fondo alla grotta, a z 28,7).
        await PutPlayer(host, play, corner + new Vector3(60.5f, 27f, 36.5f));
        await Walk(host, play, new Vector2(0f, -1f), run: true, crouch: false, seconds: 3f);
        at = play.Player.GlobalPosition - corner;
        if (at.Z > 30.5f || at.Z < 28.8f || Math.Abs(at.Y - 27f) > 0.1f)
        {
            failures.Add($"città: correndo a nord sulla terrazza dell'altare non si arriva davanti al portale (si è in {at})");
        }

        return failures;
    }

    // La galleria a ovest, verso il campo base (SNZ-363): nessuno esce dal bordo (x 0) né cade, in nessun modo di camminare.
    private static async Task<List<string>> TheWestEdge(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var corner = trial.Shown!.Position;
        var ways = new (string Name, Vector2 Way)[] { ("ovest", new(-1f, 0f)), ("nord-ovest", new(-1f, -1f)), ("sud-ovest", new(-1f, 1f)) };
        var gaits = new (string Name, bool Run, bool Crouch)[] { ("camminando", false, false), ("correndo", true, false), ("scivolando", true, true) };
        var tries = 0;
        foreach (var z in new[] { 104.4f, 105f, 105.6f })
        {
            foreach (var (wayName, way) in ways)
            {
                foreach (var (gaitName, run, crouch) in gaits)
                {
                    tries++;
                    await PutPlayer(host, play, corner + new Vector3(3.5f, 0f, z));
                    var worst = await Walk(host, play, way, run, crouch, seconds: 1.5f, corner);
                    var end = play.Player.GlobalPosition - corner;
                    if (worst.MinX < 0f || worst.MinY < -0.3f || end.X < 0f || end.Y < -0.3f)
                    {
                        failures.Add($"città: dalla galleria a ovest, da z {z}, {gaitName} verso {wayName}, si esce dal bordo (x minimo {worst.MinX:0.00}, y minimo {worst.MinY:0.00}, fine {end})");
                    }
                }
            }
        }

        GD.Print($"[test-città] galleria a ovest: {tries} prove di cammino contro il bordo");
        return failures;
    }

    /// <summary>
    /// Ogni mercante (SNZ-5) porta nel nodo <c>Merchant/Body</c> il modello col suo id, <c>res://scenes/visual/&lt;id&gt;.tscn</c>, e
    /// basta: l'animazione <c>idle</c> gira davvero (la posizione avanza), i piedi stanno sul pavimento del marcatore e la figura
    /// non esce dall'alto della capsula che ferma. Anche per InteractionCheck.
    /// </summary>
    internal static async Task<List<string>> TheMerchantModels(Node host, IEnumerable<InteractionSpot> merchants)
    {
        var failures = new List<string>();
        var players = new List<(string Id, AnimationPlayer Player, double At)>();
        foreach (var spot in merchants.ToList())
        {
            var id = spot.Marker!.Id;
            var expected = MerchantInteraction.ModelScene(id!);
            var body = spot.GetNodeOrNull<Node3D>("Merchant/Body");
            var models = body?.GetChildren().OfType<Node3D>().ToList() ?? [];
            if (models.Count != 1 || models[0].SceneFilePath != expected)
            {
                failures.Add($"città: il mercante {id} non porta il suo modello {expected} ({string.Join(", ", models.Select(model => model.SceneFilePath))})");
                continue;
            }

            var model = models[0];
            if (spot.FindChildren("*", nameof(CharacterAnimator), true, false).Count > 0 || model is ModularRig { Look: not null } || model is ModularRig { Outfit: not null })
            {
                failures.Add($"città: il mercante {id} ha ancora l'animatore o i vestiti del corpo base");
            }

            var player = model.GetNodeOrNull<AnimationPlayer>("Model/AnimationPlayer");
            if (player is not { } || !player.IsPlaying() || player.CurrentAnimation != "idle")
            {
                failures.Add($"città: il mercante {id} non è nell'animazione idle ({player?.CurrentAnimation})");
            }
            else
            {
                players.Add((id!, player, player.CurrentAnimationPosition));
            }

            // I piedi: il punto più basso della figura sta sul pavimento del marcatore, che è sotto il posto.
            var toSpot = spot.GlobalTransform.AffineInverse();
            var meshes = model.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToList();
            if (meshes.Count == 0)
            {
                failures.Add($"città: il modello del mercante {id} non ha niente da vedere");
                continue;
            }

            var bounds = meshes.Select(mesh => toSpot * mesh.GlobalTransform * mesh.GetAabb()).Aggregate((all, one) => all.Merge(one));
            var space = spot.GetWorld3D().DirectSpaceState;
            using var ray = PhysicsRayQueryParameters3D.Create(spot.GlobalPosition + (Vector3.Up * 0.3f), spot.GlobalPosition + (Vector3.Down * 0.5f), 3u);
            ray.Exclude = [spot.GetNode<StaticBody3D>("Merchant/Obstacle").GetRid()];
            var floor = space.IntersectRay(ray);
            var floorY = floor.Count > 0 ? floor["position"].AsVector3().Y - spot.GlobalPosition.Y : float.NaN;
            var capsule = (CapsuleShape3D)spot.GetNode<CollisionShape3D>("Merchant/Obstacle/Collision").Shape;
            var capsuleTop = spot.GetNode<CollisionShape3D>("Merchant/Obstacle/Collision").Position.Y + (capsule.Height / 2f);
            GD.Print($"[test-città] mercante {id}: figura da {bounds.Position.Y:0.00} a {bounds.End.Y:0.00} m, larga {bounds.Size.X:0.00} e profonda {bounds.Size.Z:0.00} m a riposo; pavimento a {floorY:0.00}; capsula alta {capsuleTop:0.00}, raggio {capsule.Radius:0.00}");
            if (float.IsNaN(floorY) || Mathf.Abs(floorY) > 0.02f || Mathf.Abs(bounds.Position.Y - floorY) > 0.02f)
            {
                failures.Add($"città: il mercante {id} non ha i piedi sul pavimento (piedi a {bounds.Position.Y:0.00}, pavimento a {floorY:0.00})");
            }

            if (bounds.End.Y > capsuleTop + 0.02f || bounds.End.Y < capsuleTop * 0.75f)
            {
                failures.Add($"città: il mercante {id} è alto {bounds.End.Y:0.00} m, la capsula che ferma {capsuleTop:0.00} m");
            }
        }

        await Frames(host, 10);
        foreach (var (id, player, at) in players)
        {
            if (!player.IsPlaying() || Mathf.IsEqualApprox(player.CurrentAnimationPosition, at))
            {
                failures.Add($"città: l'idle del mercante {id} non avanza ({at:0.000} s, poi {player.CurrentAnimationPosition:0.000} s)");
            }
        }

        return failures;
    }

    // I mercanti: chi ci cammina addosso, da dove ci si arriva a piedi, non li sposta e non li attraversa; un colpo non fa niente.
    private static async Task<List<string>> TheMerchantsStand(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var space = play.GetWorld3D().DirectSpaceState;
        foreach (var spot in Merchants(trial))
        {
            // Le botteghe stanno sulla terrazza a +3 (SNZ-363): il pavimento si cerca alla quota del mercante.
            var ground = new Ground(space, trial.Shown!.Position with { Y = spot.GlobalPosition.Y }, trial.Level!.Plan.Level.Width, trial.Level.Plan.Level.Depth);
            var id = spot.Marker!.Id;
            var home = spot.GlobalPosition;
            var obstacle = spot.GetNode<StaticBody3D>("Merchant/Obstacle");
            var obstacleHome = obstacle.GlobalPosition;
            var paths = ground.InFrontOf(home);
            if (paths.Count == 0)
            {
                failures.Add($"città: davanti al mercante {id}, oltre il bancone (da 2,7 a 4 m verso +z), non c'è un posto in cui stare in piedi da cui partire a piedi");
                continue;
            }

            var starts = new List<(Vector3 At, Vector2 Way)>();
            for (var step = 0; step < 8; step++)
            {
                var direction = new Vector2(Mathf.Cos(step * Mathf.Pi / 4f), Mathf.Sin(step * Mathf.Pi / 4f));
                for (var distance = 0.9f; distance < 1.6f; distance += 0.05f)
                {
                    var at = home + (new Vector3(direction.X, 0f, direction.Y) * distance);
                    if (Free(space, at) && paths.ContainsKey(ground.CellOf(at)))
                    {
                        starts.Add((at, direction));
                        break;
                    }
                }
            }

            var walked = 0;
            foreach (var (at, way) in starts)
            {
                walked++;
                await PutPlayer(host, play, at);
                var (_, _, closest, _) = await Walk(host, play, -way, run: true, crouch: false, seconds: 1.2f, watch: home);
                if (closest < 0.65f)
                {
                    failures.Add($"città: camminando addosso al mercante {id} da {at - trial.Shown.Position} gli si entra dentro (a {closest:0.00} m dal suo centro, i due corpi ne tengono 0,75)");
                }

                // Il colpo addosso al mercante: nessun errore, e lui resta dov'è.
                Input.ActionPress("attack");
                await PhysicsFrames(host, 6);
                Input.ActionRelease("attack");
                await PhysicsFrames(host, 20);
            }

            if (spot.GlobalPosition.DistanceTo(home) > 0.001f || obstacle.GlobalPosition.DistanceTo(obstacleHome) > 0.001f)
            {
                failures.Add($"città: il mercante {id} si è spostato ({home} → {spot.GlobalPosition})");
            }

            var nearest = paths.Keys.Select(ground.Feet).Min(at => Flat(at - home).Length());
            GD.Print($"[test-città] il mercante {id}: a piedi si arriva a {nearest:0.00} m da lui; {walked} direzioni da cui gli si cammina addosso");
        }

        return failures;
    }

    // La portata: a 2,95 m dal petto del mercante l'invito c'è, a 3,05 no; da ogni posto a portata a cui si arriva a piedi da
    // vicino c'è, e da uno a cui si arriva solo facendo il giro (un muro in mezzo) no.
    private static async Task<List<string>> TheReach(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var invite = trial.Shown!.GetNode<InteractionInvite>("InteractionInvite");
        var corner = trial.Shown.Position;
        var space = play.GetWorld3D().DirectSpaceState;
        var reach = invite.Reach;
        foreach (var spot in Merchants(trial))
        {
            var ground = new Ground(space, corner with { Y = spot.GlobalPosition.Y }, trial.Level!.Plan.Level.Width, trial.Level.Plan.Level.Depth);
            var id = spot.Marker!.Id;
            foreach (var (distance, inside) in new[] { (reach - 0.05f, true), (reach + 0.05f, false) })
            {
                await PutPlayer(host, play, spot.GlobalPosition + new Vector3(0f, 0f, distance));
                if ((invite.Chosen == spot) != inside || invite.Label.Visible != inside)
                {
                    failures.Add($"città: a {distance:0.00} m dal mercante {id} l'invito {(invite.Label.Visible ? "c'è" : "non c'è")}, atteso che {(inside ? "ci sia" : "non ci sia")}");
                }
            }

            var paths = ground.InFrontOf(spot.GlobalPosition);
            if (paths.Count == 0)
            {
                failures.Add($"città: davanti al mercante {id}, oltre il bancone (da 2,7 a 4 m verso +z), non c'è un posto in cui stare in piedi da cui partire a piedi");
                continue;
            }

            var (near, around, nearSeen, aroundSeen) = (0, 0, 0, 0);
            var examples = new List<string>();
            foreach (var (cell, walk) in paths)
            {
                var at = ground.Feet(cell);
                var straight = Flat(at - spot.GlobalPosition).Length();
                if (straight > reach - 0.05f)
                {
                    continue;
                }

                await PutPlayer(host, play, at, settle: false);
                var seen = invite.Chosen == spot;
                if (walk <= straight + 8f || !WallBetween(space, at, spot))
                {
                    near++;
                    nearSeen += seen ? 1 : 0;
                }
                else
                {
                    around++;
                    aroundSeen += seen ? 1 : 0;
                    if (seen && examples.Count < 3)
                    {
                        examples.Add($"x {at.X - corner.X:0.00} z {at.Z - corner.Z:0.00} ({straight:0.0} m in linea d'aria, {walk:0} m a piedi)");
                    }
                }
            }

            GD.Print($"[test-città] il mercante {id}: {near} posti a portata da vicino (invito da {nearSeen}), {around} dietro un muro (invito da {aroundSeen}) {string.Join("; ", examples)}");
            if (nearSeen != near)
            {
                failures.Add($"città: davanti al mercante {id}, a portata, l'invito manca da {near - nearSeen} posti su {near}");
            }

            if (aroundSeen > 0)
            {
                failures.Add($"città: l'invito del mercante {id} compare attraverso il muro da {aroundSeen} posti a cui si arriva solo facendo il giro, per esempio {string.Join("; ", examples)}");
            }
        }

        return failures;
    }

    private static Vector2 Flat(Vector3 vector) => new(vector.X, vector.Z);

    // Due mercanti a portata: l'invito è di quello al centro dello schermo, e cambia girando la camera.
    private static async Task<List<string>> TwoMerchantsInReach(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var invite = trial.Shown!.GetNode<InteractionInvite>("InteractionInvite");
        var corner = trial.Shown.Position;
        var spots = Merchants(trial).ToList();
        var homes = spots.Select(spot => spot.GlobalPosition).ToList();
        try
        {
            // Sulla strada del mercato, all'aperto: i due mercanti portati a 2 m, uno davanti e uno a destra di chi guarda.
            var at = corner + new Vector3(49.5f, 16f, 84.5f);
            await PutPlayer(host, play, at);
            var forward = -play.Camera.GlobalBasis.Z;
            forward.Y = 0f;
            forward = forward.Normalized();
            var right = play.Camera.GlobalBasis.X;
            right.Y = 0f;
            right = right.Normalized();
            foreach (var (ahead, aside) in new[] { (0, 1), (1, 0) })
            {
                spots[ahead].GlobalPosition = at + (forward * 2f);
                spots[aside].GlobalPosition = at + (right * 2f);
                await PutPlayer(host, play, at);
                if (invite.Chosen != spots[ahead])
                {
                    failures.Add($"città: con {spots[ahead].Marker!.Id} davanti e {spots[aside].Marker!.Id} a destra, a 2 m tutti e due, l'invito è «{invite.Label.Text}»");
                }
            }
        }
        finally
        {
            for (var index = 0; index < spots.Count; index++)
            {
                spots[index].GlobalPosition = homes[index];
            }
        }

        return failures;
    }

    // E e il pulsante X del controller usano l'invito una volta sola, anche tenuti premuti; senza invito non succede niente.
    private static async Task<List<string>> TheKeys(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var invite = trial.Shown!.GetNode<InteractionInvite>("InteractionInvite");
        var spots = Merchants(trial).ToList();
        var used = new List<InteractionSpot>();
        foreach (var spot in spots)
        {
            spot.Used += used.Add;
        }

        try
        {
            var blacksmith = spots.First(spot => spot.Marker!.Id == "blacksmith");
            var inputs = new (string Name, Func<bool, InputEvent> Make)[]
            {
                ("il tasto E", pressed => new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = pressed }),
                ("il pulsante X del controller", pressed => new InputEventJoypadButton { ButtonIndex = JoyButton.X, Pressed = pressed, Device = 0 }),
            };
            foreach (var (name, make) in inputs)
            {
                await PutPlayer(host, play, blacksmith.GlobalPosition + new Vector3(0f, 0f, 2.7f));
                used.Clear();
                Input.ParseInputEvent(make(true));
                await Frames(host, 20);
                Input.ParseInputEvent(make(false));
                await Frames(host, 2);
                if (used.Count != 1 || used[0] != blacksmith)
                {
                    failures.Add($"città: {name} tenuto premuto davanti al fabbro lo usa {used.Count} volte, atteso una");
                }

                // Lontano da tutti: niente.
                await PutPlayer(host, play, trial.Arrival!.Value);
                used.Clear();
                Input.ParseInputEvent(make(true));
                await Frames(host, 3);
                Input.ParseInputEvent(make(false));
                await Frames(host, 2);
                if (used.Count != 0)
                {
                    failures.Add($"città: {name} lontano dai mercanti parla con {used.Count} mercanti");
                }
            }

            // Premuto da lontano e tenuto mentre ci si avvicina: arrivati, non parla da solo.
            await PutPlayer(host, play, trial.Arrival!.Value);
            used.Clear();
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = true });
            await Frames(host, 2);
            await PutPlayer(host, play, blacksmith.GlobalPosition + new Vector3(0f, 0f, 2.7f));
            await Frames(host, 5);
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = false });
            await Frames(host, 2);
            if (used.Count != 0)
            {
                failures.Add($"città: E premuto lontano e tenuto fino al fabbro parla con lui {used.Count} volte senza una pressione nuova");
            }
        }
        finally
        {
            foreach (var spot in spots)
            {
                spot.Used -= used.Add;
            }
        }

        return failures;
    }

    // Colpi accanto a ogni barile del mercato (SNZ-363, sulla terrazza a +3): restano tutti, e fermano ancora.
    private static async Task<List<string>> BarrelsDoNotBreak(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var level = trial.Level!;
        var corner = trial.Shown!.Position;
        var space = play.GetWorld3D().DirectSpaceState;
        var barrels = level.Plan.Pieces.Where(placed => placed.Piece.Breakable).ToList();
        var copiesBefore = level.Blocks().Where(block => block.Piece.Breakable).Sum(block => block.Copies);
        foreach (var barrel in barrels)
        {
            var center = corner + new Vector3(barrel.X, barrel.Y, barrel.Z);
            foreach (var way in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) })
            {
                var from = center + (new Vector3(way.X, 0f, way.Y) * 1.1f);
                if (!Free(space, from))
                {
                    continue;
                }

                await PutPlayer(host, play, from);
                await Walk(host, play, -way, run: false, crouch: false, seconds: 0.3f);
                for (var hit = 0; hit < 3; hit++)
                {
                    Input.ActionPress("attack");
                    await PhysicsFrames(host, 4);
                    Input.ActionRelease("attack");
                    await PhysicsFrames(host, 30);
                }

                break;
            }
        }

        var copiesAfter = level.Blocks().Where(block => block.Piece.Breakable).Sum(block => block.Copies);
        if (barrels.Count == 0 || copiesAfter != copiesBefore)
        {
            failures.Add($"città: dopo i colpi i rompibili sono {copiesAfter}, prima {copiesBefore} ({barrels.Count} nel piano)");
        }

        foreach (var barrel in barrels)
        {
            var at = corner + new Vector3(barrel.X, barrel.Y + 0.5f, barrel.Z);
            if (space.IntersectPoint(new PhysicsPointQueryParameters3D { Position = at, CollisionMask = 1u }).Count == 0)
            {
                failures.Add($"città: dopo i colpi il barile in {barrel.X} {barrel.Y} {barrel.Z} non ferma più");
            }
        }

        GD.Print($"[test-città] colpi accanto a {barrels.Count} rompibili della città: {copiesAfter} copie restano ({copiesBefore} prima)");
        return failures;
    }

    /// <summary>
    /// SNZ-395: chi sta dietro un bancone lo guarda, e oltre il bancone il cliente, in ogni bottega della città, anche in quelle girate
    /// (fabbro ed erborista a 180°, la gilda a 90°). Il davanti di una figura è −Z (ARCHITETTURA §7.4, A-28): per un mercante quello del
    /// suo corpo, <c>Merchant/Body</c>, come lo mostra il gioco; per la segretaria, che è un pezzo, quello della sua copia. Deve puntare ai
    /// banchi entro 3 m, alla stessa quota, al più a 60° dal loro mezzo.
    /// </summary>
    private static List<string> TheShopkeepersFaceTheCounter(LevelTrial trial)
    {
        var failures = new List<string>();
        var corner = trial.Shown!.Position;
        var counters = trial.Level!.Plan.Pieces
            .Where(placed => placed.Piece.Id.Value.StartsWith("bab_banco", StringComparison.Ordinal) || placed.Piece.Id.Value.StartsWith("bancone", StringComparison.Ordinal))
            .Select(placed => corner + new Vector3(placed.X, placed.Y, placed.Z))
            .ToList();
        var figures = Merchants(trial)
            .Select(spot => (Who: $"il mercante {spot.Marker!.Id}", At: spot.GlobalPosition, Basis: spot.GetNode<Node3D>("Merchant/Body").GlobalBasis))
            .Concat(trial.Level.Plan.Pieces
                .Where(placed => placed.Piece.Id.Value == "bab_segretaria")
                .Select(placed => (Who: $"la segretaria in {placed.X} {placed.Y} {placed.Z}", At: corner + new Vector3(placed.X, placed.Y, placed.Z), LevelPlace.TransformOf(placed).Basis)))
            .ToList();
        if (figures.Count < 3)
        {
            failures.Add($"città: dietro i banconi ci sono {figures.Count} figure, almeno 3 attese (fabbro, erborista, segretaria della gilda)");
        }

        foreach (var (who, at, basis) in figures)
        {
            var near = counters.Where(counter => Math.Abs(counter.Y - at.Y) < 0.5f && new Vector2(counter.X - at.X, counter.Z - at.Z).Length() < 3f).ToList();
            if (near.Count == 0)
            {
                failures.Add($"città: {who} non ha un bancone entro 3 m");
                continue;
            }

            var middle = near.Aggregate(Vector3.Zero, (sum, counter) => sum + counter) / near.Count;
            var toCounter = new Vector2(middle.X - at.X, middle.Z - at.Z).Normalized();
            var front = new Vector2(-basis.Z.X, -basis.Z.Z).Normalized();
            var cosine = front.Dot(toCounter);
            GD.Print($"[test-città] {who}: guarda ({front.X:0.00}, {front.Y:0.00}), il bancone sta verso ({toCounter.X:0.00}, {toCounter.Y:0.00}), coseno {cosine:0.00}");
            if (cosine < 0.5f)
            {
                failures.Add($"città: {who} non guarda il bancone (guarda ({front.X:0.00}, {front.Y:0.00}), il bancone sta verso ({toCounter.X:0.00}, {toCounter.Y:0.00}))");
            }
        }

        return failures;
    }

    private static IEnumerable<InteractionSpot> Merchants(LevelTrial trial) =>
        trial.Level?.GetChildren().OfType<InteractionSpot>().Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant) ?? [];

    // Un posto in cui il corpo sta in piedi: niente che ferma dalle caviglie alla testa, e il pavimento sotto.
    private static bool Free(PhysicsDirectSpaceState3D space, Vector3 feet)
    {
        using var capsule = new CapsuleShape3D { Radius = 0.4f, Height = 1.6f };
        using var body = new PhysicsShapeQueryParameters3D
        {
            Shape = capsule,
            Transform = new Transform3D(Basis.Identity, feet + (Vector3.Up * 1.0f)),
            CollisionMask = 3u,
        };
        body.Exclude = [_ignored];
        if (space.IntersectShape(body, 1).Count > 0)
        {
            return false;
        }

        var floor = space.IntersectRay(PhysicsRayQueryParameters3D.Create(feet + (Vector3.Up * 0.2f), feet + (Vector3.Down * 0.3f), 3u));
        return floor.Count > 0;
    }

    // Un muro all'altezza della testa fra il posto e il mercante (il bancone, più basso, non conta; il mercante stesso nemmeno).
    private static bool WallBetween(PhysicsDirectSpaceState3D space, Vector3 feet, InteractionSpot spot)
    {
        var ray = PhysicsRayQueryParameters3D.Create(feet + (Vector3.Up * 1.7f), spot.GlobalPosition + (Vector3.Up * 1.7f), 3u);
        ray.Exclude = [spot.GetNode<StaticBody3D>("Merchant/Obstacle").GetRid()];
        return space.IntersectRay(ray).Count > 0;
    }

    // Il pavimento della città a passi di 25 cm: dove il corpo sta in piedi, e quanto si cammina da un posto agli altri.
    private sealed class Ground(PhysicsDirectSpaceState3D space, Vector3 corner, int width, int depth)
    {
        private const float Step = 0.25f;
        private readonly Dictionary<(int I, int K), bool> _free = [];

        public Vector3 Feet((int I, int K) cell) => corner + new Vector3((cell.I + 0.5f) * Step, 0f, (cell.K + 0.5f) * Step);

        public (int I, int K) CellOf(Vector3 at) => ((int)((at.X - corner.X) / Step), (int)((at.Z - corner.Z) / Step));

        // Dove si arriva a piedi partendo davanti al mercante, oltre il bancone: il primo posto in cui si sta in piedi lungo +z (le
        // botteghe della città babilonese guardano a sud, SNZ-363), da
        // 2,7 a 4 m a passi di 25 cm. Vuoto se non ce n'è nessuno.
        public Dictionary<(int I, int K), float> InFrontOf(Vector3 home)
        {
            for (var distance = 2.7f; distance <= 4.001f; distance += Step)
            {
                var walk = From(home + new Vector3(0f, 0f, distance));
                if (walk.Count > 0)
                {
                    return walk;
                }
            }

            return [];
        }

        public Dictionary<(int I, int K), float> From(Vector3 start)
        {
            var first = CellOf(start);
            var walk = new Dictionary<(int I, int K), float>();
            if (!IsFree(first))
            {
                return walk;
            }

            var queue = new PriorityQueue<(int I, int K), float>();
            walk[first] = 0f;
            queue.Enqueue(first, 0f);
            while (queue.TryDequeue(out var cell, out var length))
            {
                if (length > walk[cell])
                {
                    continue;
                }

                for (var di = -1; di <= 1; di++)
                {
                    for (var dk = -1; dk <= 1; dk++)
                    {
                        var next = (cell.I + di, cell.K + dk);
                        if ((di == 0 && dk == 0) || !IsFree(next) || (di != 0 && dk != 0 && (!IsFree((cell.I + di, cell.K)) || !IsFree((cell.I, cell.K + dk)))))
                        {
                            continue;
                        }

                        var further = length + (Step * (di != 0 && dk != 0 ? 1.4142f : 1f));
                        if (!walk.TryGetValue(next, out var known) || further < known)
                        {
                            walk[next] = further;
                            queue.Enqueue(next, further);
                        }
                    }
                }
            }

            return walk;
        }

        private bool IsFree((int I, int K) cell)
        {
            if (cell.I < 0 || cell.K < 0 || cell.I >= width / Step || cell.K >= depth / Step)
            {
                return false;
            }

            if (!_free.TryGetValue(cell, out var free))
            {
                free = Free(space, Feet(cell));
                _free[cell] = free;
            }

            return free;
        }
    }

    // Cammina nella direzione del mondo (x, z) con la camera girata a nord, e dice il punto più a sud e il più basso toccati, e quanto ci si è
    // avvicinati in pianta a <paramref name="watch"/>.
    private static async Task<(float MaxZ, float MinY, float Closest, float MinX)> Walk(Node host, TestPlay play, Vector2 way, bool run, bool crouch, float seconds, Vector3? corner = null, Vector3? watch = null)
    {
        var origin = corner ?? Vector3.Zero;
        var actions = new List<string>();
        if (way.X > 0.1f)
        {
            actions.Add("move_right");
        }

        if (way.X < -0.1f)
        {
            actions.Add("move_left");
        }

        if (way.Y > 0.1f)
        {
            actions.Add("move_down");
        }

        if (way.Y < -0.1f)
        {
            actions.Add("move_up");
        }

        if (run)
        {
            actions.Add("run");
        }

        var pitch = play.Camera.LookPitch;
        var (maxZ, minY, closest, minX) = (float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        play.Camera.SetLook(0f, pitch);
        foreach (var action in actions)
        {
            Input.ActionPress(action);
        }

        await PhysicsFrames(host, 2);
        if (crouch)
        {
            Input.ActionPress("crouch");
        }

        var frames = (int)(seconds * PhysicsFramesPerSecond);
        for (var frame = 0; frame < frames; frame++)
        {
            play.Camera.SetLook(0f, pitch);
            await PhysicsFrames(host, 1);
            var at = play.Player.GlobalPosition - origin;
            maxZ = Math.Max(maxZ, at.Z);
            minY = Math.Min(minY, at.Y);
            minX = Math.Min(minX, at.X);
            if (watch is { } point)
            {
                closest = Math.Min(closest, Flat(play.Player.GlobalPosition - point).Length());
            }
        }

        ReleaseAll();
        await PhysicsFrames(host, 20);
        var end = play.Player.GlobalPosition - origin;
        return (Math.Max(maxZ, end.Z), Math.Min(minY, end.Y), closest, Math.Min(minX, end.X));
    }

    private static void ReleaseAll()
    {
        foreach (var action in new[] { "move_left", "move_right", "move_up", "move_down", "run", "crouch", "attack", "interact" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task PutPlayer(Node host, TestPlay play, Vector3 at, bool settle = true)
    {
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await Frames(host, settle ? 2 : 1);
        play.Player.GlobalPosition = at;
        play.GetNode<Node3D>("TrialPlace").GetNode<InteractionInvite>("InteractionInvite").Refresh();
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
